using System;
using System.Data.SqlClient;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace AMONIC_Airlines.Views
{
    public partial class AddUserDialog : Window
    {
        public AddUserDialog()
        {
            InitializeComponent();
            LoadOffices();
            dpBirthDate.SelectedDate = DateTime.Now.AddYears(-25);
            cmbTitle.SelectedIndex = 0;
        }

        private void LoadOffices()
        {
            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand("SELECT ID, Title FROM Offices", conn);
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        cmbOffice.Items.Add(new { ID = reader.GetInt32(0), Name = reader[1].ToString() });
                    }
                }
            }
            if (cmbOffice.Items.Count > 0)
                cmbOffice.SelectedIndex = 0;
        }

        private bool ValidateFields()
        {
            bool isValid = true;

            lblFirstNameError.Visibility = Visibility.Collapsed;
            lblLastNameError.Visibility = Visibility.Collapsed;
            lblEmailError.Visibility = Visibility.Collapsed;
            lblPasswordError.Visibility = Visibility.Collapsed;
            lblBirthError.Visibility = Visibility.Collapsed;
            lblTitleError.Visibility = Visibility.Collapsed;
            lblOfficeError.Visibility = Visibility.Collapsed;

            if (!DatabaseHelper.IsValidName(txtFirstName.Text))
            {
                lblFirstNameError.Text = "Имя: только буквы (2-50 символов)";
                lblFirstNameError.Visibility = Visibility.Visible;
                isValid = false;
            }

            if (!DatabaseHelper.IsValidName(txtLastName.Text))
            {
                lblLastNameError.Text = "Фамилия: только буквы (2-50 символов)";
                lblLastNameError.Visibility = Visibility.Visible;
                isValid = false;
            }

            if (!DatabaseHelper.IsValidEmail(txtEmail.Text))
            {
                lblEmailError.Text = "Введите корректный email";
                lblEmailError.Visibility = Visibility.Visible;
                isValid = false;
            }

            if (!DatabaseHelper.IsValidPassword(txtPassword.Password))
            {
                lblPasswordError.Text = "Пароль не менее 4 символов";
                lblPasswordError.Visibility = Visibility.Visible;
                isValid = false;
            }

            if (!dpBirthDate.SelectedDate.HasValue)
            {
                lblBirthError.Text = "Выберите дату рождения";
                lblBirthError.Visibility = Visibility.Visible;
                isValid = false;
            }
            else
            {
                int age = DateTime.Now.Year - dpBirthDate.SelectedDate.Value.Year;
                if (dpBirthDate.SelectedDate.Value > DateTime.Now.AddYears(-age)) age--;
                if (age < 18 || age > 100)
                {
                    lblBirthError.Text = "Возраст от 18 до 100 лет";
                    lblBirthError.Visibility = Visibility.Visible;
                    isValid = false;
                }
            }

            if (cmbTitle.SelectedItem == null)
            {
                lblTitleError.Text = "Выберите должность";
                lblTitleError.Visibility = Visibility.Visible;
                isValid = false;
            }

            if (cmbOffice.SelectedItem == null)
            {
                lblOfficeError.Text = "Выберите офис";
                lblOfficeError.Visibility = Visibility.Visible;
                isValid = false;
            }

            return isValid;
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateFields())
                return;

            string hash = DatabaseHelper.GetMD5(txtPassword.Password);
            string title = ((ComboBoxItem)cmbTitle.SelectedItem).Content.ToString();

            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();

                SqlCommand checkCmd = new SqlCommand("SELECT COUNT(*) FROM Users WHERE Email = @Email", conn);
                checkCmd.Parameters.AddWithValue("@Email", txtEmail.Text);
                if ((int)checkCmd.ExecuteScalar() > 0)
                {
                    lblEmailError.Text = "Пользователь с таким email уже существует";
                    lblEmailError.Visibility = Visibility.Visible;
                    return;
                }

                int newId = (int)new SqlCommand("SELECT ISNULL(MAX(ID), 0) + 1 FROM Users", conn).ExecuteScalar();
                int officeId = (int)((dynamic)cmbOffice.SelectedItem).ID;

                SqlCommand insertCmd = new SqlCommand(
                    "INSERT INTO Users (ID, FirstName, LastName, Email, Password, Active, BirthDate, Title) " +
                    "VALUES (@id, @fn, @ln, @em, @p, 1, @bd, @title)", conn);
                insertCmd.Parameters.AddWithValue("@id", newId);
                insertCmd.Parameters.AddWithValue("@fn", txtFirstName.Text);
                insertCmd.Parameters.AddWithValue("@ln", txtLastName.Text);
                insertCmd.Parameters.AddWithValue("@em", txtEmail.Text);
                insertCmd.Parameters.AddWithValue("@p", hash);
                insertCmd.Parameters.AddWithValue("@bd", dpBirthDate.SelectedDate.Value);
                insertCmd.Parameters.AddWithValue("@title", title);
                insertCmd.ExecuteNonQuery();

                new SqlCommand($"INSERT INTO UserRole (UserID, RoleID) VALUES ({newId}, 2)", conn).ExecuteNonQuery();
                new SqlCommand($"INSERT INTO UserOffice (UserID, OfficeID) VALUES ({newId}, {officeId})", conn).ExecuteNonQuery();
            }

            MessageBox.Show("Пользователь успешно добавлен", "Успех");
            this.DialogResult = true;
            this.Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }
}