using System;
using System.Collections.ObjectModel;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using AMONIC_Airlines.Models;
using Microsoft.Win32;

namespace AMONIC_Airlines.Views
{
    public partial class ScheduleWindow : Window
    {
        private ObservableCollection<Schedule> _schedules = new ObservableCollection<Schedule>();

        public ScheduleWindow()
        {
            InitializeComponent();
            LoadAirports();
            LoadSchedules();
        }

        private void LoadAirports()
        {
            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand("SELECT IATAcode, Name FROM Airports ORDER BY Name", conn);
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    cmbFrom.Items.Add(new { Code = "", Name = "Все" });
                    cmbTo.Items.Add(new { Code = "", Name = "Все" });
                    while (reader.Read())
                    {
                        string code = reader[0].ToString();
                        string name = $"{code} - {reader[1]}";
                        cmbFrom.Items.Add(new { Code = code, Name = name });
                        cmbTo.Items.Add(new { Code = code, Name = name });
                    }
                }
            }
            cmbFrom.DisplayMemberPath = "Name";
            cmbTo.DisplayMemberPath = "Name";
            cmbFrom.SelectedIndex = 0;
            cmbTo.SelectedIndex = 0;
        }

        private void LoadSchedules()
        {
            _schedules.Clear();

            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                string filter = "";

                if (cmbFrom.SelectedIndex > 0)
                {
                    var from = (dynamic)cmbFrom.SelectedItem;
                    filter += $" AND a1.IATAcode = '{from.Code}'";
                }
                if (cmbTo.SelectedIndex > 0)
                {
                    var to = (dynamic)cmbTo.SelectedItem;
                    filter += $" AND a2.IATAcode = '{to.Code}'";
                }
                if (dpDate.SelectedDate.HasValue)
                {
                    filter += $" AND s.Date = '{dpDate.SelectedDate.Value:yyyy-MM-dd}'";
                }
                if (!string.IsNullOrEmpty(txtFlightNumber.Text))
                {
                    filter += $" AND s.FlightNumber = '{txtFlightNumber.Text}'";
                }

                string sql = $@"SELECT s.ID, s.Date, s.Time, s.FlightNumber, s.EconomyPrice, s.BusinessPrice, s.Status,
                               a1.IATAcode as FromA, a2.IATAcode as ToA, ac.Name as AircraftName
                               FROM Schedules s
                               JOIN Routes r ON s.RouteID = r.ID
                               JOIN Airports a1 ON r.DepartureAirportID = a1.ID
                               JOIN Airports a2 ON r.ArrivalAirportID = a2.ID
                               JOIN AirCrafts ac ON s.AirCraftID = ac.ID
                               WHERE 1=1 {filter}
                               ORDER BY s.Date, s.Time";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        decimal economy = reader.GetDecimal(4);
                        decimal business = reader.GetDecimal(5);
                        decimal firstClass = Math.Floor(business * 1.30m);

                        _schedules.Add(new Schedule
                        {
                            ID = reader.GetInt32(0),
                            Date = reader.GetDateTime(1).ToString("dd.MM.yyyy"),
                            Time = reader.GetTimeSpan(2).ToString(),
                            FlightNumber = reader[3].ToString(),
                            EconomyPrice = economy.ToString("C"),
                            BusinessPrice = business.ToString("C"),
                            FirstClassPrice = firstClass.ToString("C"),
                            FromAirport = reader[7].ToString(),
                            ToAirport = reader[8].ToString(),
                            Aircraft = reader[9].ToString(),
                            Status = reader[6].ToString()
                        });
                    }
                }
            }
            dgSchedules.ItemsSource = _schedules;
        }

        private void BtnSearch_Click(object sender, RoutedEventArgs e)
        {
            LoadSchedules();
        }

        private void BtnToggleStatus_Click(object sender, RoutedEventArgs e)
        {
            if (dgSchedules.SelectedItem == null)
            {
                MessageBox.Show("Выберите рейс", "Предупреждение");
                return;
            }

            Schedule selected = (Schedule)dgSchedules.SelectedItem;
            string newStatus = selected.Status == "OK" ? "CANCELLED" : "OK";

            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand("UPDATE Schedules SET Status = @Status WHERE ID = @ID", conn);
                cmd.Parameters.AddWithValue("@Status", newStatus);
                cmd.Parameters.AddWithValue("@ID", selected.ID);
                cmd.ExecuteNonQuery();
            }

            LoadSchedules();
            MessageBox.Show($"Статус рейса изменён на {(newStatus == "OK" ? "ПОДТВЕРЖДЁН" : "ОТМЕНЁН")}", "Успех");
        }

        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            if (dgSchedules.SelectedItem == null)
            {
                MessageBox.Show("Выберите рейс", "Предупреждение");
                return;
            }

            Schedule selected = (Schedule)dgSchedules.SelectedItem;

            Window editWindow = new Window
            {
                Title = "Редактирование рейса",
                Width = 400,
                Height = 350,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ResizeMode = ResizeMode.NoResize
            };

            StackPanel panel = new StackPanel { Margin = new Thickness(20) };

            panel.Children.Add(new TextBlock { Text = "Дата:", Margin = new Thickness(0, 0, 0, 5) });
            DatePicker dpDate = new DatePicker
            {
                SelectedDate = DateTime.ParseExact(selected.Date, "dd.MM.yyyy", null),
                Height = 30
            };
            panel.Children.Add(dpDate);

            panel.Children.Add(new TextBlock { Text = "Время (ЧЧ:ММ:СС):", Margin = new Thickness(0, 10, 0, 5) });
            TextBox txtTime = new TextBox { Text = selected.Time, Height = 30 };
            panel.Children.Add(txtTime);

            panel.Children.Add(new TextBlock { Text = "Цена эконом класса:", Margin = new Thickness(0, 10, 0, 5) });
            TextBox txtPrice = new TextBox
            {
                Text = selected.EconomyPrice.Replace("$", "").Replace("₽", ""),
                Height = 30
            };
            panel.Children.Add(txtPrice);

            Button btnSave = new Button
            {
                Content = "СОХРАНИТЬ",
                Style = (Style)FindResource("Btn"),
                Height = 40,
                Margin = new Thickness(0, 20, 0, 0)
            };

            btnSave.Click += (s, ev) =>
            {
                if (!dpDate.SelectedDate.HasValue)
                {
                    MessageBox.Show("Выберите дату", "Ошибка");
                    return;
                }
                if (!TimeSpan.TryParse(txtTime.Text, out TimeSpan time))
                {
                    MessageBox.Show("Неверный формат времени (пример: 14:30:00)", "Ошибка");
                    return;
                }
                if (!decimal.TryParse(txtPrice.Text, out decimal price))
                {
                    MessageBox.Show("Неверный формат цены", "Ошибка");
                    return;
                }
                if (price < 0)
                {
                    MessageBox.Show("Цена не может быть отрицательной", "Ошибка");
                    return;
                }

                using (SqlConnection conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    SqlCommand cmd = new SqlCommand(
                        "UPDATE Schedules SET Date = @Date, Time = @Time, EconomyPrice = @Price, BusinessPrice = @BusPrice WHERE ID = @ID", conn);
                    cmd.Parameters.AddWithValue("@Date", dpDate.SelectedDate.Value);
                    cmd.Parameters.AddWithValue("@Time", time);
                    cmd.Parameters.AddWithValue("@Price", price);
                    cmd.Parameters.AddWithValue("@BusPrice", price * 1.35m);
                    cmd.Parameters.AddWithValue("@ID", selected.ID);
                    cmd.ExecuteNonQuery();
                }
                LoadSchedules();
                editWindow.Close();
                MessageBox.Show("Рейс обновлён", "Успех");
            };
            panel.Children.Add(btnSave);

            editWindow.Content = panel;
            editWindow.ShowDialog();
        }

        private void BtnImport_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog
            {
                Filter = "CSV Files|*.csv",
                Title = "Выберите CSV файл"
            };

            if (dialog.ShowDialog() == true)
            {
                ImportCSV(dialog.FileName);
            }
        }

        private void ImportCSV(string filePath)
        {
            int added = 0, edited = 0, errors = 0;
            var lines = File.ReadAllLines(filePath).Skip(1);

            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();

                foreach (string line in lines)
                {
                    try
                    {
                        string[] parts = line.Split(',');
                        if (parts.Length < 9)
                        {
                            errors++;
                            continue;
                        }

                        string action = parts[0].Trim();
                        DateTime date = DateTime.Parse(parts[1].Trim());
                        TimeSpan time = TimeSpan.Parse(parts[2].Trim());
                        string flightNumber = parts[3].Trim();
                        string fromCode = parts[4].Trim();
                        string toCode = parts[5].Trim();
                        decimal price = decimal.Parse(parts[7].Trim());
                        string status = parts[8].Trim() == "CANCELLED" ? "CANCELLED" : "OK";

                        int fromId = GetAirportId(conn, fromCode);
                        int toId = GetAirportId(conn, toCode);
                        int routeId = GetRouteId(conn, fromId, toId);
                        int aircraftId = 1;

                        if (action == "ADD")
                        {
                            SqlCommand checkCmd = new SqlCommand(
                                "SELECT COUNT(*) FROM Schedules WHERE FlightNumber = @fn AND Date = @date", conn);
                            checkCmd.Parameters.AddWithValue("@fn", flightNumber);
                            checkCmd.Parameters.AddWithValue("@date", date);
                            if ((int)checkCmd.ExecuteScalar() > 0)
                            {
                                errors++;
                                continue;
                            }

                            SqlCommand insertCmd = new SqlCommand(
                                "INSERT INTO Schedules (Date, Time, AirCraftID, RouteID, FlightNumber, EconomyPrice, BusinessPrice, Status) " +
                                "VALUES (@date, @time, @ac, @route, @fn, @price, @busprice, @status)", conn);
                            insertCmd.Parameters.AddWithValue("@date", date);
                            insertCmd.Parameters.AddWithValue("@time", time);
                            insertCmd.Parameters.AddWithValue("@ac", aircraftId);
                            insertCmd.Parameters.AddWithValue("@route", routeId);
                            insertCmd.Parameters.AddWithValue("@fn", flightNumber);
                            insertCmd.Parameters.AddWithValue("@price", price);
                            insertCmd.Parameters.AddWithValue("@busprice", price * 1.35m);
                            insertCmd.Parameters.AddWithValue("@status", status);
                            insertCmd.ExecuteNonQuery();
                            added++;
                        }
                        else if (action == "EDIT")
                        {
                            SqlCommand updateCmd = new SqlCommand(
                                "UPDATE Schedules SET Date = @date, Time = @time, RouteID = @route, " +
                                "EconomyPrice = @price, BusinessPrice = @busprice, Status = @status " +
                                "WHERE FlightNumber = @fn AND Date = @date", conn);
                            updateCmd.Parameters.AddWithValue("@date", date);
                            updateCmd.Parameters.AddWithValue("@time", time);
                            updateCmd.Parameters.AddWithValue("@route", routeId);
                            updateCmd.Parameters.AddWithValue("@price", price);
                            updateCmd.Parameters.AddWithValue("@busprice", price * 1.35m);
                            updateCmd.Parameters.AddWithValue("@status", status);
                            updateCmd.Parameters.AddWithValue("@fn", flightNumber);
                            int rows = updateCmd.ExecuteNonQuery();
                            if (rows > 0) edited++;
                            else errors++;
                        }
                    }
                    catch
                    {
                        errors++;
                    }
                }
            }

            MessageBox.Show($"Импорт завершён\nДобавлено: {added}\nИзменено: {edited}\nОшибок: {errors}", "Результат импорта");
            LoadSchedules();
        }

        private int GetAirportId(SqlConnection conn, string iataCode)
        {
            SqlCommand cmd = new SqlCommand("SELECT ID FROM Airports WHERE IATAcode = @code", conn);
            cmd.Parameters.AddWithValue("@code", iataCode);
            return (int)cmd.ExecuteScalar();
        }

        private int GetRouteId(SqlConnection conn, int fromId, int toId)
        {
            SqlCommand cmd = new SqlCommand("SELECT ID FROM Routes WHERE DepartureAirportID = @from AND ArrivalAirportID = @to", conn);
            cmd.Parameters.AddWithValue("@from", fromId);
            cmd.Parameters.AddWithValue("@to", toId);
            return (int)cmd.ExecuteScalar();
        }

        private void BtnExit_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}