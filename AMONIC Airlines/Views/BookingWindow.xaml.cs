using System;
using System.Collections.ObjectModel;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using AMONIC_Airlines.Models;

namespace AMONIC_Airlines.Views
{
    public partial class BookingWindow : Window
    {
        private ObservableCollection<Flight> _outboundFlights = new ObservableCollection<Flight>();
        private ObservableCollection<Flight> _returnFlights = new ObservableCollection<Flight>();

        public BookingWindow()
        {
            InitializeComponent();
            LoadAirports();
        }

        private void LoadAirports()
        {
            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand("SELECT IATAcode, Name FROM Airports ORDER BY Name", conn);
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    cmbFrom.Items.Add(new { Code = "", Name = "-- Выберите аэропорт --" });
                    cmbTo.Items.Add(new { Code = "", Name = "-- Выберите аэропорт --" });

                    while (reader.Read())
                    {
                        string code = reader["IATAcode"].ToString();
                        string name = reader["Name"].ToString();
                        var item = new { Code = code, Name = $"{code} - {name}" };
                        cmbFrom.Items.Add(item);
                        cmbTo.Items.Add(item);
                    }
                }
            }
            cmbFrom.DisplayMemberPath = "Name";
            cmbFrom.SelectedIndex = 0;
            cmbTo.DisplayMemberPath = "Name";
            cmbTo.SelectedIndex = 0;
            dpDeparture.SelectedDate = DateTime.Now.AddDays(1);
        }

        private void TicketTypeChanged(object sender, SelectionChangedEventArgs e)
        {
            bool isRound = cmbTicketType.SelectedIndex == 1;
            dpReturn.IsEnabled = isRound;
            if (isRound)
            {
                dpReturn.SelectedDate = DateTime.Now.AddDays(8);
            }
        }

        private void BtnSearch_Click(object sender, RoutedEventArgs e)
        {
            if (cmbFrom.SelectedIndex == 0)
            {
                MessageBox.Show("Выберите аэропорт вылета", "Предупреждение");
                return;
            }
            if (cmbTo.SelectedIndex == 0)
            {
                MessageBox.Show("Выберите аэропорт прибытия", "Предупреждение");
                return;
            }
            if (!dpDeparture.SelectedDate.HasValue)
            {
                MessageBox.Show("Выберите дату вылета", "Предупреждение");
                return;
            }

            string fromCode = ((dynamic)cmbFrom.SelectedItem).Code;
            string toCode = ((dynamic)cmbTo.SelectedItem).Code;
            DateTime depDate = dpDeparture.SelectedDate.Value;

            if (fromCode == toCode)
            {
                MessageBox.Show("Аэропорты вылета и прибытия не могут совпадать", "Ошибка");
                return;
            }

            SearchFlights(fromCode, toCode, depDate, _outboundFlights, dgOutbound);

            if (cmbTicketType.SelectedIndex == 1 && dpReturn.SelectedDate.HasValue)
            {
                DateTime retDate = dpReturn.SelectedDate.Value;
                if (retDate <= depDate)
                {
                    MessageBox.Show("Дата возврата должна быть позже даты вылета", "Ошибка");
                    return;
                }
                SearchFlights(toCode, fromCode, retDate, _returnFlights, dgReturn);
                lblReturn.Visibility = Visibility.Visible;
                dgReturn.Visibility = Visibility.Visible;
            }
            else
            {
                lblReturn.Visibility = Visibility.Collapsed;
                dgReturn.Visibility = Visibility.Collapsed;
            }
        }

        private void SearchFlights(string fromCode, string toCode, DateTime date, ObservableCollection<Flight> flightsList, DataGrid grid)
        {
            flightsList.Clear();

            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();

                string sql = @"SELECT s.ID, s.Date, s.Time, s.FlightNumber, s.EconomyPrice,
                              a1.IATAcode as FromA, a2.IATAcode as ToA, ac.Name as AircraftName
                              FROM Schedules s
                              JOIN Routes r ON s.RouteID = r.ID
                              JOIN Airports a1 ON r.DepartureAirportID = a1.ID
                              JOIN Airports a2 ON r.ArrivalAirportID = a2.ID
                              JOIN AirCrafts ac ON s.AirCraftID = ac.ID
                              WHERE a1.IATAcode = @From AND a2.IATAcode = @To
                              AND s.Date = @Date AND s.Status = 'OK'";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@From", fromCode);
                    cmd.Parameters.AddWithValue("@To", toCode);
                    cmd.Parameters.AddWithValue("@Date", date.Date);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            decimal basePrice = reader.GetDecimal(4);
                            string cabin = ((ComboBoxItem)cmbCabinClass.SelectedItem).Content.ToString();
                            decimal finalPrice = CalculatePrice(basePrice, cabin);

                            flightsList.Add(new Flight
                            {
                                ID = reader.GetInt32(0),
                                FromAirport = reader[5].ToString(),
                                ToAirport = reader[6].ToString(),
                                DateTime = $"{reader.GetDateTime(1):dd.MM.yyyy} {reader.GetTimeSpan(2)}",
                                FlightNumber = reader[3].ToString(),
                                Aircraft = reader[7].ToString(),
                                Price = finalPrice.ToString("C")
                            });
                        }
                    }
                }

                if (flightsList.Count == 0)
                {
                    SearchConnectingFlights(conn, fromCode, toCode, date, flightsList);
                }
            }
            grid.ItemsSource = flightsList;
        }

        private void SearchConnectingFlights(SqlConnection conn, string fromCode, string toCode, DateTime date, ObservableCollection<Flight> flightsList)
        {
            string sql = @"SELECT s1.ID, s1.Date, s1.Time, s1.FlightNumber, s1.EconomyPrice,
                          a1.IATAcode as From1, a2.IATAcode as To1,
                          s2.ID, s2.Date, s2.Time, s2.FlightNumber, s2.EconomyPrice,
                          a3.IATAcode as From2, a4.IATAcode as To2,
                          ac1.Name as Aircraft1, ac2.Name as Aircraft2
                          FROM Schedules s1
                          JOIN Routes r1 ON s1.RouteID = r1.ID
                          JOIN Airports a1 ON r1.DepartureAirportID = a1.ID
                          JOIN Airports a2 ON r1.ArrivalAirportID = a2.ID
                          JOIN AirCrafts ac1 ON s1.AirCraftID = ac1.ID
                          JOIN Schedules s2 ON s2.Date = @Date
                          JOIN Routes r2 ON s2.RouteID = r2.ID
                          JOIN Airports a3 ON r2.DepartureAirportID = a3.ID
                          JOIN Airports a4 ON r2.ArrivalAirportID = a4.ID
                          JOIN AirCrafts ac2 ON s2.AirCraftID = ac2.ID
                          WHERE a1.IATAcode = @From AND a4.IATAcode = @To
                          AND a2.IATAcode = a3.IATAcode
                          AND s1.Date = @Date AND s2.Date = @Date
                          AND s1.Status = 'OK' AND s2.Status = 'OK'";

            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@From", fromCode);
                cmd.Parameters.AddWithValue("@To", toCode);
                cmd.Parameters.AddWithValue("@Date", date.Date);

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        decimal price1 = reader.GetDecimal(4);
                        decimal price2 = reader.GetDecimal(11);
                        decimal totalPrice = price1 + price2;

                        string cabin = ((ComboBoxItem)cmbCabinClass.SelectedItem).Content.ToString();
                        totalPrice = CalculatePrice(totalPrice, cabin);

                        string dateTime1 = $"{reader.GetDateTime(1):dd.MM.yyyy} {reader.GetTimeSpan(2)}";
                        string dateTime2 = $"{reader.GetDateTime(8):dd.MM.yyyy} {reader.GetTimeSpan(9)}";

                        flightsList.Add(new Flight
                        {
                            ID = -1,
                            FromAirport = reader[5].ToString(),
                            ToAirport = reader[13].ToString(),
                            DateTime = $"{dateTime1} → {dateTime2}",
                            FlightNumber = $"{reader[3]} → {reader[10]}",
                            Aircraft = $"{reader[14]} → {reader[15]}",
                            Price = totalPrice.ToString("C")
                        });
                    }
                }
            }
        }

        private decimal CalculatePrice(decimal basePrice, string cabinClass)
        {
            if (cabinClass == "Бизнес")
                return Math.Floor(basePrice * 1.35m);
            if (cabinClass == "Первый")
                return Math.Floor(basePrice * 1.35m * 1.30m);
            return basePrice;
        }

        private void BtnConfirm_Click(object sender, RoutedEventArgs e)
        {
            if (dgOutbound.SelectedItem == null)
            {
                MessageBox.Show("Выберите рейс туда", "Предупреждение");
                return;
            }

            var selectedOutbound = dgOutbound.SelectedItem;
            object selectedReturn = null;

            if (cmbTicketType.SelectedIndex == 1 && dgReturn.Visibility == Visibility.Visible)
            {
                if (dgReturn.SelectedItem == null)
                {
                    MessageBox.Show("Выберите обратный рейс", "Предупреждение");
                    return;
                }
                selectedReturn = dgReturn.SelectedItem;
            }

            if (!int.TryParse(txtPassCount.Text, out int count) || count < 1)
            {
                MessageBox.Show("Введите корректное количество пассажиров", "Ошибка");
                return;
            }

            PassengerDialog dialog = new PassengerDialog(count, selectedOutbound, selectedReturn);
            dialog.Owner = this;
            dialog.ShowDialog();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}