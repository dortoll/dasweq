using System;
using System.Collections.ObjectModel;
using System.Data.SqlClient;
using System.Windows;

namespace AMONIC_Airlines.Views
{
    public partial class UserSessionsWindow : Window
    {
        public UserSessionsWindow(int userId, string firstName, string lastName)
        {
            InitializeComponent();
            txtTitle.Text = $"Активность: {firstName} {lastName}";
            LoadSessions(userId);
        }

        private void LoadSessions(int userId)
        {
            var sessions = new ObservableCollection<SessionItem>();

            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand(
                    "SELECT EntranceDateTime, ExitDateTime, Crash FROM UserSession WHERE UserID = @uid ORDER BY EntranceDateTime DESC", conn);
                cmd.Parameters.AddWithValue("@uid", userId);

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        DateTime entrance = reader.GetDateTime(0);
                        string crash = reader["Crash"]?.ToString() ?? "";
                        string exitStr = "";
                        string duration = "";

                        if (!reader.IsDBNull(1))
                        {
                            DateTime exit = reader.GetDateTime(1);
                            exitStr = exit.ToString("dd.MM.yyyy HH:mm:ss");
                            TimeSpan diff = exit - entrance;
                            duration = $"{diff.Hours:D2}:{diff.Minutes:D2}:{diff.Seconds:D2}";
                        }
                        else
                        {
                            duration = "Активна";
                        }

                        sessions.Add(new SessionItem
                        {
                            Entrance = entrance.ToString("dd.MM.yyyy HH:mm:ss"),
                            Exit = exitStr,
                            Duration = duration,
                            Crash = crash == "YES" ? "Сбой" : ""
                        });
                    }
                }
            }

            dgSessions.ItemsSource = sessions;

            int crashCount = 0;
            foreach (var s in sessions)
                if (s.Crash == "Сбой") crashCount++;
            txtStats.Text = $"Всего сессий: {sessions.Count} | Сбоев: {crashCount}";
        }

        private void Exit(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private class SessionItem
        {
            public string Entrance { get; set; }
            public string Exit { get; set; }
            public string Duration { get; set; }
            public string Crash { get; set; }
        }
    }
}