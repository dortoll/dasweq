using System;
using System.Collections.ObjectModel;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using AMONIC_Airlines.Models;

namespace AMONIC_Airlines.Views
{
    public partial class ExtraServicesWindow : Window
    {
        private ObservableCollection<ServiceItem> _services = new ObservableCollection<ServiceItem>();
        private int _currentTicketId = 0;
        private string _currentCabinClass = "";

        public ExtraServicesWindow()
        {
            InitializeComponent();
            LoadServices();
        }

        private void LoadServices()
        {
            try
            {
                using (SqlConnection conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    SqlCommand cmd = new SqlCommand(
                        @"SELECT a.ID, a.Service, a.Price, ct.Name as CabinType 
                          FROM Amenities a
                          JOIN AmenitiesCabinType act ON a.ID = act.AmenitiesID
                          JOIN CabinType ct ON act.CabinTypeID = ct.ID
                          ORDER BY a.ID", conn);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        _services.Clear();
                        while (reader.Read())
                        {
                            _services.Add(new ServiceItem
                            {
                                ID = reader.GetInt32(0),
                                Name = reader[1].ToString(),
                                Price = reader.GetDecimal(2).ToString("C"),
                                CabinType = reader[3].ToString(),
                                Selected = false,
                                IsAvailable = true
                            });
                        }
                    }
                }
                lvServices.ItemsSource = _services;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки услуг: {ex.Message}", "Ошибка");
            }
        }

        private void BtnSearch_Click(object sender, RoutedEventArgs e)
        {
            string refCode = txtBookingRef.Text.Trim().ToUpper();
            if (string.IsNullOrEmpty(refCode))
            {
                MessageBox.Show("Введите номер бронирования", "Предупреждение");
                return;
            }

            try
            {
                using (SqlConnection conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();

                    SqlCommand cmd = new SqlCommand(
                        @"SELECT t.ID, t.FirstName, t.LastName, t.PassportNumber,
                          s.Date, s.Time, s.FlightNumber,
                          a1.IATAcode as FromAirport, a2.IATAcode as ToAirport,
                          ct.Name as CabinType
                          FROM Tickets t
                          JOIN Schedules s ON t.ScheduleID = s.ID
                          JOIN Routes r ON s.RouteID = r.ID
                          JOIN Airports a1 ON r.DepartureAirportID = a1.ID
                          JOIN Airports a2 ON r.ArrivalAirportID = a2.ID
                          JOIN CabinType ct ON t.CabinTypeID = ct.ID
                          WHERE t.BookingReference = @ref AND t.UserID = @uid", conn);

                    cmd.Parameters.AddWithValue("@ref", refCode);
                    cmd.Parameters.AddWithValue("@uid", App.CurrentUserId);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            _currentTicketId = reader.GetInt32(0);
                            _currentCabinClass = reader[9].ToString();

                            string flightDate = reader.GetDateTime(4).ToString("dd.MM.yyyy");
                            string flightTime = reader.GetTimeSpan(5).ToString();
                            txtFlightInfo.Text = $"Рейс {reader[6]}: {reader[7]} → {reader[8]}, {flightDate} {flightTime}";
                            txtPassengerInfo.Text = $"Пассажир: {reader[1]} {reader[2]}, Паспорт: {reader[3]}";
                            txtCabinInfo.Text = $"Класс обслуживания: {_currentCabinClass}";

                            reader.Close();

                            UpdateServicesAvailability();
                            LoadExistingServices(conn, _currentTicketId);
                        }
                        else
                        {
                            MessageBox.Show("Бронирование не найдено", "Информация");
                            txtFlightInfo.Text = "";
                            txtPassengerInfo.Text = "";
                            txtCabinInfo.Text = "";
                            _currentTicketId = 0;
                            foreach (var service in _services)
                            {
                                service.Selected = false;
                                service.IsAvailable = true;
                            }
                            UpdateTotal();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка поиска: {ex.Message}", "Ошибка");
            }
        }

        private void UpdateServicesAvailability()
        {
            foreach (var service in _services)
            {
                if (_currentCabinClass == "Economy" && service.CabinType == "Economy")
                    service.IsAvailable = true;
                else if (_currentCabinClass == "Business" && (service.CabinType == "Economy" || service.CabinType == "Business"))
                    service.IsAvailable = true;
                else if (_currentCabinClass == "First Class" && (service.CabinType == "Economy" || service.CabinType == "Business" || service.CabinType == "First Class"))
                    service.IsAvailable = true;
                else
                    service.IsAvailable = false;

                if (!service.IsAvailable)
                    service.Selected = false;
            }
            lvServices.Items.Refresh();
        }

        private void LoadExistingServices(SqlConnection conn, int ticketId)
        {
            foreach (var service in _services)
                service.Selected = false;

            using (SqlCommand cmd = new SqlCommand("SELECT AmenityID FROM AmenitiesTickets WHERE TicketID = @tid", conn))
            {
                cmd.Parameters.AddWithValue("@tid", ticketId);
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        int amenityId = reader.GetInt32(0);
                        var service = _services.FirstOrDefault(s => s.ID == amenityId);
                        if (service != null && service.IsAvailable)
                            service.Selected = true;
                    }
                }
            }
            UpdateTotal();
        }

        private void UpdateTotal()
        {
            try
            {
                decimal total = 0;
                foreach (var service in _services.Where(s => s.Selected && s.IsAvailable))
                {
                    decimal price = decimal.Parse(service.Price, System.Globalization.NumberStyles.Currency);
                    total += price;
                }
                txtTotal.Text = total.ToString("C");
            }
            catch
            {
                txtTotal.Text = "0.00";
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (_currentTicketId == 0)
            {
                MessageBox.Show("Сначала найдите бронирование", "Предупреждение");
                return;
            }

            try
            {
                using (SqlConnection conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();

                    using (SqlCommand deleteCmd = new SqlCommand("DELETE FROM AmenitiesTickets WHERE TicketID = @tid", conn))
                    {
                        deleteCmd.Parameters.AddWithValue("@tid", _currentTicketId);
                        deleteCmd.ExecuteNonQuery();
                    }

                    foreach (var service in _services.Where(s => s.Selected && s.IsAvailable))
                    {
                        using (SqlCommand insertCmd = new SqlCommand("INSERT INTO AmenitiesTickets VALUES (@aid, @tid)", conn))
                        {
                            insertCmd.Parameters.AddWithValue("@aid", service.ID);
                            insertCmd.Parameters.AddWithValue("@tid", _currentTicketId);
                            insertCmd.ExecuteNonQuery();
                        }
                    }
                }
                MessageBox.Show("Услуги успешно сохранены", "Успех");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка");
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }

    public class ServiceItem : System.ComponentModel.INotifyPropertyChanged
    {
        public int ID { get; set; }
        public string Name { get; set; }
        public string Price { get; set; }
        public string CabinType { get; set; }

        private bool _selected;
        public bool Selected
        {
            get => _selected;
            set
            {
                _selected = value;
                OnPropertyChanged("Selected");
            }
        }

        private bool _isAvailable;
        public bool IsAvailable
        {
            get => _isAvailable;
            set
            {
                _isAvailable = value;
                OnPropertyChanged("IsAvailable");
            }
        }

        public event System.ComponentModel.PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name)
        {
            PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(name));
        }
    }
}