using System;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Threading;

namespace AMONIC_Airlines.Views
{
    public partial class MainWindow : Window
    {
        private int _failedAttempts = 0;
        private bool _isLocked = false;
        private DispatcherTimer _lockTimer;
        private int _remainingSeconds;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            if (_isLocked)
            {
                ShowError($"Система заблокирована. Подождите {_remainingSeconds} секунд", true);
                return;
            }

            string email = txtEmail.Text.Trim();
            string password = txtPassword.Password;

            if (string.IsNullOrEmpty(email))
            {
                ShowError("Введите email", true);
                return;
            }

            if (!DatabaseHelper.IsValidEmail(email))
            {
                ShowError("Введите корректный email", true);
                return;
            }

            if (string.IsNullOrEmpty(password))
            {
                ShowError("Введите пароль", true);
                return;
            }

            string hash = DatabaseHelper.GetMD5(password);

            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                string sql = @"SELECT u.ID, u.FirstName, u.LastName, u.Active, r.Title as Role 
                              FROM Users u
                              JOIN UserRole ur ON u.ID = ur.UserID
                              JOIN Role r ON ur.RoleID = r.ID
                              WHERE u.Email = @Email AND u.Password = @Password";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Email", email);
                    cmd.Parameters.AddWithValue("@Password", hash);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            bool active = reader.GetBoolean(3);
                            if (!active)
                            {
                                ShowError("Аккаунт заблокирован. Обратитесь к администратору.", true);
                                return;
                            }

                            App.CurrentUserId = reader.GetInt32(0);
                            App.CurrentUserName = reader["FirstName"] + " " + reader["LastName"];
                            App.CurrentUserRole = reader["Role"].ToString();

                            reader.Close();

                            SqlCommand getIdCmd = new SqlCommand("SELECT ISNULL(MAX(ID), 0) + 1 FROM UserSession", conn);
                            int newSessionId = (int)getIdCmd.ExecuteScalar();

                            SqlCommand logCmd = new SqlCommand("INSERT INTO UserSession (ID, UserID, EntranceDateTime) VALUES (@id, @uid, GETDATE())", conn);
                            logCmd.Parameters.AddWithValue("@id", newSessionId);
                            logCmd.Parameters.AddWithValue("@uid", App.CurrentUserId);
                            logCmd.ExecuteNonQuery();

                            _failedAttempts = 0;

                            if (App.CurrentUserRole == "Administrator")
                            {
                                AdminDashboard admin = new AdminDashboard();
                                admin.Show();
                            }
                            else
                            {
                                UserDashboard user = new UserDashboard();
                                user.Show();
                            }
                            this.Close();
                        }
                        else
                        {
                            _failedAttempts++;
                            ShowError($"Неверный email или пароль. Попыток: {_failedAttempts}", true);

                            if (_failedAttempts >= 3)
                            {
                                StartLockout();
                            }
                        }
                    }
                }
            }
        }

        private void StartLockout()
        {
            _isLocked = true;
            _remainingSeconds = 10;
            btnLogin.IsEnabled = false;

            _lockTimer = new DispatcherTimer();
            _lockTimer.Interval = TimeSpan.FromSeconds(1);
            _lockTimer.Tick += (s, e) =>
            {
                _remainingSeconds--;
                if (_remainingSeconds <= 0)
                {
                    _lockTimer.Stop();
                    _isLocked = false;
                    btnLogin.IsEnabled = true;
                    _failedAttempts = 0;
                    lblError.Text = "";
                    lblError.Visibility = Visibility.Collapsed;
                }
                else
                {
                    ShowError($"Слишком много попыток. Подождите {_remainingSeconds} секунд", true);
                }
            };
            _lockTimer.Start();
        }

        private void BtnForgot_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void ShowError(string message, bool isError)
        {
            lblError.Text = message;
            lblError.Visibility = Visibility.Visible;
            if (!isError)
                lblError.Foreground = System.Windows.Media.Brushes.Green;
            else
                lblError.Foreground = System.Windows.Media.Brushes.Red;
        }
    }
}