using System;
using System.Collections.ObjectModel;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Media;
using AMONIC_Airlines.Models;

namespace AMONIC_Airlines.Views
{
    public partial class AdminDashboard : Window
    {
        private ObservableCollection<UserEx> _users = new ObservableCollection<UserEx>();
        private ObservableCollection<UserEx> _allUsers = new ObservableCollection<UserEx>();

        public AdminDashboard()
        {
            InitializeComponent();
            LoadUsers();
            LoadOffices();
        }

        private void LoadUsers()
        {
            _users.Clear();
            _allUsers.Clear();

            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                string sql = @"SELECT u.ID, u.FirstName, u.LastName, u.Email, u.BirthDate, u.Active, u.Title,
                              r.Title as Role, o.Title as Office
                              FROM Users u
                              JOIN UserRole ur ON u.ID = ur.UserID
                              JOIN Role r ON ur.RoleID = r.ID
                              JOIN UserOffice uo ON u.ID = uo.UserID
                              JOIN Offices o ON uo.OfficeID = o.ID";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        DateTime birth = reader.GetDateTime(4);
                        int age = DateTime.Now.Year - birth.Year;
                        if (birth > DateTime.Now.AddYears(-age)) age--;

                        bool isActive = reader.GetBoolean(5);

                        UserEx user = new UserEx
                        {
                            ID = reader.GetInt32(0),
                            FirstName = reader[1].ToString(),
                            LastName = reader[2].ToString(),
                            Email = reader[3].ToString(),
                            Age = age,
                            Active = isActive,
                            Title = reader[6].ToString(),
                            Role = reader[7].ToString(),
                            Office = reader[8].ToString(),
                            Status = isActive ? "Активен" : "Заблокирован",
                            RowColor = isActive ? Brushes.White : (SolidColorBrush)new BrushConverter().ConvertFromString("#FFCCCC")
                        };
                        _users.Add(user);
                        _allUsers.Add(user);
                    }
                }
            }
            dgUsers.ItemsSource = _users;
        }

        private void LoadOffices()
        {
            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand("SELECT Title FROM Offices", conn);
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    cmbOffice.Items.Add("Все офисы");
                    while (reader.Read())
                    {
                        cmbOffice.Items.Add(reader[0].ToString());
                    }
                }
            }
            cmbOffice.SelectedIndex = 0;
        }

        private void FilterOffice(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (cmbOffice.SelectedIndex <= 0)
            {
                dgUsers.ItemsSource = _allUsers;
                return;
            }

            string office = cmbOffice.SelectedItem.ToString();
            var filtered = new ObservableCollection<UserEx>();
            foreach (var user in _allUsers)
            {
                if (user.Office == office)
                    filtered.Add(user);
            }
            dgUsers.ItemsSource = filtered;
        }

        private void ClearFilter(object sender, RoutedEventArgs e)
        {
            cmbOffice.SelectedIndex = 0;
        }

        private void ToggleBlock(object sender, RoutedEventArgs e)
        {
            if (dgUsers.SelectedItem == null)
            {
                MessageBox.Show("Выберите пользователя", "Предупреждение");
                return;
            }

            UserEx selected = (UserEx)dgUsers.SelectedItem;

            if (selected.Role == "Administrator")
            {
                MessageBox.Show("Нельзя заблокировать администратора", "Ошибка");
                return;
            }

            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand("UPDATE Users SET Active = @Active WHERE ID = @ID", conn);
                cmd.Parameters.AddWithValue("@Active", !selected.Active);
                cmd.Parameters.AddWithValue("@ID", selected.ID);
                cmd.ExecuteNonQuery();
            }

            LoadUsers();
            MessageBox.Show($"Пользователь {(selected.Active ? "заблокирован" : "разблокирован")}", "Успех");
        }

        private void ChangeRole(object sender, RoutedEventArgs e)
        {
            if (dgUsers.SelectedItem == null)
            {
                MessageBox.Show("Выберите пользователя", "Предупреждение");
                return;
            }

            UserEx selected = (UserEx)dgUsers.SelectedItem;

            if (selected.Role == "Administrator")
            {
                MessageBox.Show("Пользователь уже администратор", "Информация");
                return;
            }

            ChangeRoleDialog dialog = new ChangeRoleDialog(selected.ID, selected.FirstName, selected.LastName, selected.Email, selected.Office);
            dialog.Owner = this;
            dialog.ShowDialog();
            LoadUsers();
        }

        private void OpenUserActivity(object sender, RoutedEventArgs e)
        {
            if (dgUsers.SelectedItem == null)
            {
                MessageBox.Show("Выберите пользователя", "Предупреждение");
                return;
            }

            var selected = (UserEx)dgUsers.SelectedItem;
            UserSessionsWindow sessionsWindow = new UserSessionsWindow(selected.ID, selected.FirstName, selected.LastName);
            sessionsWindow.Owner = this;
            sessionsWindow.ShowDialog();
        }



        private void AddUser(object sender, RoutedEventArgs e)
        {
            AddUserDialog dialog = new AddUserDialog();
            dialog.Owner = this;
            if (dialog.ShowDialog() == true)
                LoadUsers();
        }

        private void OpenSchedule(object sender, RoutedEventArgs e)
        {
            ScheduleWindow schedule = new ScheduleWindow();
            schedule.Owner = this;
            schedule.ShowDialog();
        }

        private void OpenTickets(object sender, RoutedEventArgs e)
        {
            TicketsWindow tickets = new TicketsWindow();
            tickets.Owner = this;
            tickets.ShowDialog();
        }

        private void OpenReports(object sender, RoutedEventArgs e)
        {
            ReportsWindow reports = new ReportsWindow();
            reports.Owner = this;
            reports.ShowDialog();
        }

        private void Exit(object sender, RoutedEventArgs e)
        {
            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand("UPDATE UserSession SET ExitDateTime = GETDATE() WHERE UserID = @uid AND ExitDateTime IS NULL", conn);
                cmd.Parameters.AddWithValue("@uid", App.CurrentUserId);
                cmd.ExecuteNonQuery();
            }
            this.Close();
        }
        private void OpenServicesReport(object sender, RoutedEventArgs e)
        {
            ExtraServicesReportWindow report = new ExtraServicesReportWindow();
            report.Owner = this;
            report.ShowDialog();
        }
    }

    public class UserEx
    {
        public int ID { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
        public int Age { get; set; }
        public bool Active { get; set; }
        public string Role { get; set; }
        public string Office { get; set; }
        public string Title { get; set; }
        public string Status { get; set; }
        public Brush RowColor { get; set; }
    }
}