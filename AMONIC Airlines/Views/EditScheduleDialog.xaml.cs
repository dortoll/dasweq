using System;
using System.Data.SqlClient;
using System.Windows;

namespace AMONIC_Airlines.Views
{
    public partial class EditScheduleDialog : Window
    {
        private int _scheduleId;

        public EditScheduleDialog(int scheduleId, string flightNumber, DateTime date, TimeSpan time,
            int fromAirportId, int toAirportId, int aircraftId, decimal economyPrice, string status)
        {
            InitializeComponent();
            _scheduleId = scheduleId;

            txtFlightNumber.Text = flightNumber;
            dpDate.SelectedDate = date;
            txtTime.Text = time.ToString();

            if (status == "OK")
                cmbStatus.SelectedIndex = 0;
            else
                cmbStatus.SelectedIndex = 1;

            LoadAirports(fromAirportId, toAirportId);
            LoadAircraft(aircraftId);

            txtEconomyPrice.Text = economyPrice.ToString();
            UpdatePrices();
        }

        private void LoadAirports(int fromId, int toId)
        {
            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand("SELECT ID, IATAcode, Name FROM Airports ORDER BY Name", conn);
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        int id = reader.GetInt32(0);
                        string name = $"{reader["IATAcode"]} - {reader["Name"]}";
                        var item = new { ID = id, Name = name };
                        cmbFromAirport.Items.Add(item);
                        cmbToAirport.Items.Add(item);

                        if (id == fromId)
                            cmbFromAirport.SelectedItem = item;
                        if (id == toId)
                            cmbToAirport.SelectedItem = item;
                    }
                }
            }
            cmbFromAirport.DisplayMemberPath = "Name";
            cmbToAirport.DisplayMemberPath = "Name";
        }

        private void LoadAircraft(int aircraftId)
        {
            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand("SELECT ID, Name FROM AirCrafts ORDER BY Name", conn);
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        int id = reader.GetInt32(0);
                        string name = reader[1].ToString();
                        var item = new { ID = id, Name = name };
                        cmbAircraft.Items.Add(item);

                        if (id == aircraftId)
                            cmbAircraft.SelectedItem = item;
                    }
                }
            }
            cmbAircraft.DisplayMemberPath = "Name";
        }

        private void UpdatePrices()
        {
            if (decimal.TryParse(txtEconomyPrice.Text, out decimal ecoPrice))
            {
                decimal businessPrice = Math.Floor(ecoPrice * 1.35m);
                decimal firstClassPrice = Math.Floor(businessPrice * 1.30m);
                txtBusinessPrice.Text = businessPrice.ToString("C");
                txtFirstClassPrice.Text = firstClassPrice.ToString("C");
            }
            else
            {
                txtBusinessPrice.Text = "0.00";
                txtFirstClassPrice.Text = "0.00";
            }
        }

        private bool ValidateFields()
        {
            bool isValid = true;
            lblTimeError.Visibility = Visibility.Collapsed;
            lblAirportError.Visibility = Visibility.Collapsed;
            lblPriceError.Visibility = Visibility.Collapsed;

            if (!TimeSpan.TryParse(txtTime.Text, out TimeSpan time))
            {
                lblTimeError.Text = "Введите время в формате ЧЧ:ММ:СС";
                lblTimeError.Visibility = Visibility.Visible;
                isValid = false;
            }

            if (cmbFromAirport.SelectedItem == null || cmbToAirport.SelectedItem == null)
            {
                lblAirportError.Text = "Выберите аэропорты вылета и прибытия";
                lblAirportError.Visibility = Visibility.Visible;
                isValid = false;
            }

            dynamic from = cmbFromAirport.SelectedItem;
            dynamic to = cmbToAirport.SelectedItem;
            if (from != null && to != null && from.ID == to.ID)
            {
                lblAirportError.Text = "Аэропорт вылета и прибытия не могут совпадать";
                lblAirportError.Visibility = Visibility.Visible;
                isValid = false;
            }

            if (!decimal.TryParse(txtEconomyPrice.Text, out decimal price) || price < 0)
            {
                lblPriceError.Text = "Введите корректную цену (неотрицательное число)";
                lblPriceError.Visibility = Visibility.Visible;
                isValid = false;
            }

            return isValid;
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateFields())
                return;

            DateTime date = dpDate.SelectedDate.Value;
            TimeSpan time = TimeSpan.Parse(txtTime.Text);
            int fromId = (int)((dynamic)cmbFromAirport.SelectedItem).ID;
            int toId = (int)((dynamic)cmbToAirport.SelectedItem).ID;
            int aircraftId = (int)((dynamic)cmbAircraft.SelectedItem).ID;
            decimal economyPrice = decimal.Parse(txtEconomyPrice.Text);
            decimal businessPrice = Math.Floor(economyPrice * 1.35m);
            string status = cmbStatus.SelectedIndex == 0 ? "OK" : "CANCELLED";

            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();

                int routeId = 0;
                SqlCommand routeCmd = new SqlCommand(
                    "SELECT ID FROM Routes WHERE DepartureAirportID = @from AND ArrivalAirportID = @to", conn);
                routeCmd.Parameters.AddWithValue("@from", fromId);
                routeCmd.Parameters.AddWithValue("@to", toId);
                object result = routeCmd.ExecuteScalar();

                if (result == null)
                {
                    SqlCommand insertRoute = new SqlCommand(
                        "INSERT INTO Routes (DepartureAirportID, ArrivalAirportID, Distance, FlightTime) VALUES (@from, @to, 0, '00:00:00'); SELECT SCOPE_IDENTITY();", conn);
                    insertRoute.Parameters.AddWithValue("@from", fromId);
                    insertRoute.Parameters.AddWithValue("@to", toId);
                    routeId = Convert.ToInt32(insertRoute.ExecuteScalar());
                }
                else
                {
                    routeId = (int)result;
                }

                SqlCommand updateCmd = new SqlCommand(
                    "UPDATE Schedules SET Date = @date, Time = @time, AirCraftID = @ac, RouteID = @route, " +
                    "EconomyPrice = @eco, BusinessPrice = @bus, Status = @status WHERE ID = @id", conn);
                updateCmd.Parameters.AddWithValue("@date", date);
                updateCmd.Parameters.AddWithValue("@time", time);
                updateCmd.Parameters.AddWithValue("@ac", aircraftId);
                updateCmd.Parameters.AddWithValue("@route", routeId);
                updateCmd.Parameters.AddWithValue("@eco", economyPrice);
                updateCmd.Parameters.AddWithValue("@bus", businessPrice);
                updateCmd.Parameters.AddWithValue("@status", status);
                updateCmd.Parameters.AddWithValue("@id", _scheduleId);
                updateCmd.ExecuteNonQuery();
            }

            DialogResult = true;
            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}