using System;
using System.Collections.ObjectModel;
using System.Data.SqlClient;
using System.Windows;

namespace AMONIC_Airlines.Views
{
    public partial class ExtraServicesReportWindow : Window
    {
        public ExtraServicesReportWindow()
        {
            InitializeComponent();
            dpStartDate.SelectedDate = DateTime.Now.AddDays(-30);
            dpEndDate.SelectedDate = DateTime.Now;
            LoadReport();
        }

        private void LoadReport()
        {
            var list = new ObservableCollection<ServiceReportItem>();
            decimal totalRevenue = 0;

            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();

                string sql = @"
                    SELECT 
                        a.Service,
                        COUNT(at.AmenityID) as Quantity,
                        SUM(a.Price) as TotalRevenue,
                        (SELECT TOP 1 ct.Name 
                         FROM AmenitiesCabinType act 
                         JOIN CabinType ct ON act.CabinTypeID = ct.ID 
                         WHERE act.AmenitiesID = a.ID 
                         GROUP BY ct.Name 
                         ORDER BY COUNT(*) DESC) as PopularCabin
                    FROM AmenitiesTickets at
                    JOIN Amenities a ON at.AmenityID = a.ID
                    JOIN Tickets t ON at.TicketID = t.ID
                    JOIN Schedules s ON t.ScheduleID = s.ID
                    WHERE (@StartDate IS NULL OR s.Date >= @StartDate)
                    AND (@EndDate IS NULL OR s.Date <= @EndDate)
                    GROUP BY a.ID, a.Service
                    ORDER BY Quantity DESC";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@StartDate", dpStartDate.SelectedDate.HasValue ? dpStartDate.SelectedDate.Value : (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@EndDate", dpEndDate.SelectedDate.HasValue ? dpEndDate.SelectedDate.Value : (object)DBNull.Value);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            decimal revenue = reader.GetDecimal(2);
                            totalRevenue += revenue;

                            list.Add(new ServiceReportItem
                            {
                                ServiceName = reader[0].ToString(),
                                Quantity = reader.GetInt32(1),
                                TotalRevenue = revenue.ToString("C"),
                                PopularCabin = reader[3].ToString()
                            });
                        }
                    }
                }
            }

            dgServices.ItemsSource = list;
            txtTotal.Text = $"Общая выручка: {totalRevenue:C}";
        }

        private void BtnSearch_Click(object sender, RoutedEventArgs e)
        {
            LoadReport();
        }

        private void BtnReset_Click(object sender, RoutedEventArgs e)
        {
            dpStartDate.SelectedDate = DateTime.Now.AddDays(-30);
            dpEndDate.SelectedDate = DateTime.Now;
            LoadReport();
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private class ServiceReportItem
        {
            public string ServiceName { get; set; }
            public int Quantity { get; set; }
            public string TotalRevenue { get; set; }
            public string PopularCabin { get; set; }
        }
    }
}