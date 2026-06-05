using System;
using System.Collections.ObjectModel;
using System.Data.SqlClient;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using AMONIC_Airlines.Models;

namespace AMONIC_Airlines.Views
{
    public partial class TicketsWindow : Window
    {
        private ObservableCollection<Ticket> _tickets = new ObservableCollection<Ticket>();
        private ObservableCollection<Ticket> _allTickets = new ObservableCollection<Ticket>();

        public TicketsWindow()
        {
            InitializeComponent();
            LoadTickets();
        }

        private void LoadTickets()
        {
            _tickets.Clear();
            _allTickets.Clear();

            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                string sql = @"SELECT t.ID, t.BookingReference, t.FirstName, t.LastName, t.Phone, t.PassportNumber,
                              s.FlightNumber, s.Date as FlightDate, s.EconomyPrice,
                              a1.IATAcode as FromAirport, a2.IATAcode as ToAirport,
                              ct.Name as CabinClass
                              FROM Tickets t
                              JOIN Schedules s ON t.ScheduleID = s.ID
                              JOIN Routes r ON s.RouteID = r.ID
                              JOIN Airports a1 ON r.DepartureAirportID = a1.ID
                              JOIN Airports a2 ON r.ArrivalAirportID = a2.ID
                              JOIN CabinType ct ON t.CabinTypeID = ct.ID";

                if (App.CurrentUserRole != "Administrator")
                {
                    sql += " WHERE t.UserID = @uid";
                }

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    if (App.CurrentUserRole != "Administrator")
                    {
                        cmd.Parameters.AddWithValue("@uid", App.CurrentUserId);
                    }

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            Ticket ticket = new Ticket
                            {
                                ID = reader.GetInt32(0),
                                BookingReference = reader[1].ToString(),
                                PassengerName = reader[2] + " " + reader[3],
                                Phone = reader[4].ToString(),
                                PassportNumber = reader[5].ToString(),
                                FlightNumber = reader[6].ToString(),
                                FlightDate = reader.GetDateTime(7),
                                Price = reader.GetDecimal(8),
                                FromAirport = reader[9].ToString(),
                                ToAirport = reader[10].ToString(),
                                CabinClass = reader[11].ToString()
                            };
                            _tickets.Add(ticket);
                            _allTickets.Add(ticket);
                        }
                    }
                }
            }
            dgTickets.ItemsSource = _tickets;
        }

        private bool IsValidName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return false;
            return Regex.IsMatch(name, @"^[a-zA-Zа-яА-ЯёЁ\s\-]{2,50}$");
        }

        private bool IsValidPhone(string phone)
        {
            if (string.IsNullOrWhiteSpace(phone)) return false;
            return Regex.IsMatch(phone, @"^[\d\s\-+\(\)]{5,20}$");
        }

        private bool IsValidPassport(string passport)
        {
            if (string.IsNullOrWhiteSpace(passport)) return false;
            return Regex.IsMatch(passport, @"^[A-Za-z0-9]{5,20}$");
        }

        private void SearchTicket(object sender, RoutedEventArgs e)
        {
            string search = txtSearch.Text.Trim().ToUpper();
            if (string.IsNullOrEmpty(search))
            {
                dgTickets.ItemsSource = _allTickets;
                return;
            }

            var filtered = new ObservableCollection<Ticket>();
            foreach (var ticket in _allTickets)
            {
                if (ticket.BookingReference.ToUpper().Contains(search))
                    filtered.Add(ticket);
            }
            dgTickets.ItemsSource = filtered;
        }

        private void SearchByPassport(object sender, RoutedEventArgs e)
        {
            string passport = txtPassportSearch.Text.Trim();
            if (string.IsNullOrEmpty(passport))
            {
                dgTickets.ItemsSource = _allTickets;
                return;
            }

            var filtered = new ObservableCollection<Ticket>();
            foreach (var ticket in _allTickets)
            {
                if (ticket.PassportNumber.Contains(passport))
                    filtered.Add(ticket);
            }
            dgTickets.ItemsSource = filtered;
        }

        private void ClearSearch(object sender, RoutedEventArgs e)
        {
            txtSearch.Text = "";
            txtPassportSearch.Text = "";
            dgTickets.ItemsSource = _allTickets;
        }

        private void EditTicket(object sender, RoutedEventArgs e)
        {
            if (dgTickets.SelectedItem == null)
            {
                MessageBox.Show("Выберите билет для редактирования", "Предупреждение");
                return;
            }

            Ticket selected = (Ticket)dgTickets.SelectedItem;

            Window editWindow = new Window
            {
                Title = "Редактирование билета",
                Width = 450,
                Height = 550,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ResizeMode = ResizeMode.NoResize
            };

            StackPanel panel = new StackPanel { Margin = new Thickness(20) };

            panel.Children.Add(new TextBlock { Text = "Номер бронирования:", FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 5) });
            TextBlock tbRef = new TextBlock { Text = selected.BookingReference, Margin = new Thickness(0, 0, 0, 15) };
            panel.Children.Add(tbRef);

            panel.Children.Add(new TextBlock { Text = "Рейс:", FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 5) });
            TextBlock tbFlight = new TextBlock { Text = $"{selected.FromAirport} → {selected.ToAirport}, {selected.FlightNumber}, {selected.FlightDate:dd.MM.yyyy}", Margin = new Thickness(0, 0, 0, 15) };
            panel.Children.Add(tbFlight);

            panel.Children.Add(new TextBlock { Text = "Имя пассажира:", Margin = new Thickness(0, 0, 0, 5) });
            TextBox txtFirstName = new TextBox { Text = selected.PassengerName.Split(' ')[0], Height = 30 };
            panel.Children.Add(txtFirstName);
            TextBlock lblFirstNameError = new TextBlock { Foreground = System.Windows.Media.Brushes.Red, FontSize = 10, Visibility = Visibility.Collapsed };
            panel.Children.Add(lblFirstNameError);

            panel.Children.Add(new TextBlock { Text = "Фамилия пассажира:", Margin = new Thickness(0, 10, 0, 5) });
            TextBox txtLastName = new TextBox { Text = selected.PassengerName.Split(' ')[1], Height = 30 };
            panel.Children.Add(txtLastName);
            TextBlock lblLastNameError = new TextBlock { Foreground = System.Windows.Media.Brushes.Red, FontSize = 10, Visibility = Visibility.Collapsed };
            panel.Children.Add(lblLastNameError);

            panel.Children.Add(new TextBlock { Text = "Телефон:", Margin = new Thickness(0, 10, 0, 5) });
            TextBox txtPhone = new TextBox { Text = selected.Phone, Height = 30 };
            panel.Children.Add(txtPhone);
            TextBlock lblPhoneError = new TextBlock { Foreground = System.Windows.Media.Brushes.Red, FontSize = 10, Visibility = Visibility.Collapsed };
            panel.Children.Add(lblPhoneError);

            panel.Children.Add(new TextBlock { Text = "Номер паспорта:", Margin = new Thickness(0, 10, 0, 5) });
            TextBox txtPassport = new TextBox { Text = selected.PassportNumber, Height = 30 };
            panel.Children.Add(txtPassport);
            TextBlock lblPassportError = new TextBlock { Foreground = System.Windows.Media.Brushes.Red, FontSize = 10, Visibility = Visibility.Collapsed };
            panel.Children.Add(lblPassportError);

            panel.Children.Add(new TextBlock { Text = "Класс обслуживания:", Margin = new Thickness(0, 10, 0, 5) });
            ComboBox cmbCabin = new ComboBox { Height = 30 };
            cmbCabin.Items.Add("Economy");
            cmbCabin.Items.Add("Business");
            cmbCabin.Items.Add("First Class");
            cmbCabin.SelectedItem = selected.CabinClass;
            panel.Children.Add(cmbCabin);

            Button btnSave = new Button
            {
                Content = "СОХРАНИТЬ",
                Style = (Style)FindResource("Btn"),
                Height = 40,
                Margin = new Thickness(0, 20, 0, 0)
            };

            btnSave.Click += (s, ev) =>
            {
                bool isValid = true;
                lblFirstNameError.Visibility = Visibility.Collapsed;
                lblLastNameError.Visibility = Visibility.Collapsed;
                lblPhoneError.Visibility = Visibility.Collapsed;
                lblPassportError.Visibility = Visibility.Collapsed;

                if (!IsValidName(txtFirstName.Text))
                {
                    lblFirstNameError.Text = "Имя должно содержать только буквы";
                    lblFirstNameError.Visibility = Visibility.Visible;
                    isValid = false;
                }

                if (!IsValidName(txtLastName.Text))
                {
                    lblLastNameError.Text = "Фамилия должна содержать только буквы";
                    lblLastNameError.Visibility = Visibility.Visible;
                    isValid = false;
                }

                if (!IsValidPhone(txtPhone.Text))
                {
                    lblPhoneError.Text = "Введите корректный номер телефона";
                    lblPhoneError.Visibility = Visibility.Visible;
                    isValid = false;
                }

                if (!IsValidPassport(txtPassport.Text))
                {
                    lblPassportError.Text = "Паспорт: 5-20 букв и цифр";
                    lblPassportError.Visibility = Visibility.Visible;
                    isValid = false;
                }

                if (!isValid) return;

                int cabinId = cmbCabin.SelectedIndex + 1;

                using (SqlConnection conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    SqlCommand cmd = new SqlCommand(
                        "UPDATE Tickets SET FirstName = @fn, LastName = @ln, Phone = @phone, PassportNumber = @pass, CabinTypeID = @cid WHERE ID = @id", conn);
                    cmd.Parameters.AddWithValue("@fn", txtFirstName.Text);
                    cmd.Parameters.AddWithValue("@ln", txtLastName.Text);
                    cmd.Parameters.AddWithValue("@phone", txtPhone.Text);
                    cmd.Parameters.AddWithValue("@pass", txtPassport.Text);
                    cmd.Parameters.AddWithValue("@cid", cabinId);
                    cmd.Parameters.AddWithValue("@id", selected.ID);
                    cmd.ExecuteNonQuery();
                }

                LoadTickets();
                editWindow.Close();
                MessageBox.Show("Билет обновлён", "Успех");
            };
            panel.Children.Add(btnSave);

            editWindow.Content = panel;
            editWindow.ShowDialog();
        }

        private void DeleteTicket(object sender, RoutedEventArgs e)
        {
            if (dgTickets.SelectedItem == null)
            {
                MessageBox.Show("Выберите билет для удаления", "Предупреждение");
                return;
            }

            Ticket selected = (Ticket)dgTickets.SelectedItem;

            if (MessageBox.Show($"Удалить билет {selected.BookingReference} для {selected.PassengerName}?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                using (SqlConnection conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    SqlCommand cmd = new SqlCommand("DELETE FROM Tickets WHERE ID = @id", conn);
                    cmd.Parameters.AddWithValue("@id", selected.ID);
                    cmd.ExecuteNonQuery();
                }
                LoadTickets();
                MessageBox.Show("Билет удалён", "Успех");
            }
        }

        private void Exit(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}