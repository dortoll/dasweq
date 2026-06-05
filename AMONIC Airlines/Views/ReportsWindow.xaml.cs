using System;
using System.Collections.ObjectModel;
using System.Data.SqlClient;
using System.Windows;

namespace AMONIC_Airlines.Views
{
    public partial class ReportsWindow : Window
    {
        public ReportsWindow()
        {
            InitializeComponent();
            LoadSummary();
        }

        private void LoadSummary()
        {
            var list = new ObservableCollection<SummaryItem>();

            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                string sql = @"SELECT q.text, AVG(sq.Answer) as AvgScore, COUNT(sq.Answer) as ResponseCount
                              FROM SurveyQuestion sq
                              JOIN Question q ON sq.Question_ID = q.question_id
                              WHERE sq.Answer BETWEEN 1 AND 7
                              GROUP BY q.text";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new SummaryItem
                        {
                            Question = reader[0].ToString(),
                            AverageScore = Math.Round(Convert.ToDouble(reader[1]), 2).ToString(),
                            ResponseCount = reader[2].ToString()
                        });
                    }
                }

                SqlCommand countCmd = new SqlCommand("SELECT COUNT(*) FROM Survey", conn);
                int total = (int)countCmd.ExecuteScalar();
                txtSampleSize.Text = $"Размер выборки: {total}";
            }
            dgSummary.ItemsSource = list;
        }

        private void BtnDetailed_Click(object sender, RoutedEventArgs e)
        {
            DetailedReport detailed = new DetailedReport();
            detailed.Owner = this;
            detailed.ShowDialog();
        }

        private void BtnExit_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }

    public class SummaryItem
    {
        public string Question { get; set; }
        public string AverageScore { get; set; }
        public string ResponseCount { get; set; }
    }
}