using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AMONIC_Airlines.Views
{
    public partial class DetailedReport : Window
    {
        public DetailedReport()
        {
            InitializeComponent();
            LoadReport();
        }

        private void BtnApply_Click(object sender, RoutedEventArgs e)
        {
            LoadReport();
        }

        private void LoadReport()
        {
            spQuestions.Content = null;
            StackPanel mainPanel = new StackPanel();

            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();

                SqlCommand cmd = new SqlCommand("SELECT question_id, text FROM Question", conn);
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    var questions = new List<QuestionItem>();
                    while (reader.Read())
                    {
                        questions.Add(new QuestionItem
                        {
                            ID = reader.GetInt32(0),
                            Text = reader[1].ToString()
                        });
                    }
                    reader.Close();

                    foreach (var q in questions)
                    {
                        int[] distribution = GetAnswerDistribution(conn, q.ID);
                        mainPanel.Children.Add(CreateReportTable(q.Text, distribution));
                    }
                }
            }
            spQuestions.Content = mainPanel;
        }

        private int[] GetAnswerDistribution(SqlConnection conn, int questionId)
        {
            int[] distribution = new int[7];
            string sql = "SELECT Answer, COUNT(*) FROM SurveyQuestion WHERE Question_ID = @qid AND Answer BETWEEN 1 AND 7 GROUP BY Answer";

            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@qid", questionId);
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        int answer = reader.GetInt32(0);
                        int count = reader.GetInt32(1);
                        if (answer >= 1 && answer <= 7)
                            distribution[answer - 1] = count;
                    }
                }
            }
            return distribution;
        }

        private Border CreateReportTable(string title, int[] data)
        {
            string[] labels = { "Великолепно", "Очень хорошо", "Хорошо", "Нормально", "Нужно улучшить", "Плохо", "Не знаю" };

            Border border = new Border
            {
                BorderBrush = Brushes.LightGray,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(5),
                Margin = new Thickness(0, 0, 0, 15),
                Padding = new Thickness(15)
            };

            StackPanel mainPanel = new StackPanel();

            TextBlock titleBlock = new TextBlock
            {
                Text = title,
                FontWeight = FontWeights.Bold,
                FontSize = 14,
                Foreground = (Brush)FindResource("Blue"),
                Margin = new Thickness(0, 0, 0, 15)
            };
            mainPanel.Children.Add(titleBlock);

            DataGrid grid = new DataGrid
            {
                AutoGenerateColumns = false,
                IsReadOnly = true,
                Height = 250,
                AlternatingRowBackground = (Brush)FindResource("LightYellow")
            };

            grid.Columns.Add(new DataGridTextColumn { Header = "Оценка", Binding = new System.Windows.Data.Binding("Rating"), Width = 200 });
            grid.Columns.Add(new DataGridTextColumn { Header = "Количество", Binding = new System.Windows.Data.Binding("Count"), Width = 120 });
            grid.Columns.Add(new DataGridTextColumn { Header = "Процент", Binding = new System.Windows.Data.Binding("Percentage"), Width = 120 });

            var items = new List<RatingItem>();
            int total = 0;
            foreach (int val in data) total += val;

            for (int i = 0; i < data.Length; i++)
            {
                items.Add(new RatingItem
                {
                    Rating = labels[i],
                    Count = data[i],
                    Percentage = total > 0 ? ((double)data[i] / total * 100).ToString("F1") + "%" : "0%"
                });
            }
            grid.ItemsSource = items;
            mainPanel.Children.Add(grid);

            border.Child = mainPanel;
            return border;
        }

        private class QuestionItem
        {
            public int ID { get; set; }
            public string Text { get; set; }
        }

        private class RatingItem
        {
            public string Rating { get; set; }
            public int Count { get; set; }
            public string Percentage { get; set; }
        }
    }
}