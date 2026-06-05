using System;
using System.Windows;
using System.Data.SqlClient;

namespace AMONIC_Airlines.Views
{
    public partial class UserDashboard : Window
    {
        public UserDashboard()
        {
            InitializeComponent();
            txtWelcome.Text = $"Добро пожаловать, {App.CurrentUserName}!";
        }

        private void MyTickets(object sender, RoutedEventArgs e)
        {
            TicketsWindow tickets = new TicketsWindow();
            tickets.Owner = this;
            tickets.ShowDialog();
        }

        private void BookFlight(object sender, RoutedEventArgs e)
        {
            BookingWindow booking = new BookingWindow();
            booking.Owner = this;
            booking.ShowDialog();
        }

        private void ExtraServices(object sender, RoutedEventArgs e)
        {
            ExtraServicesWindow services = new ExtraServicesWindow();
            services.Owner = this;
            services.ShowDialog();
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
    }
}