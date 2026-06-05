using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Text.RegularExpressions;
using System.Windows;

namespace AMONIC_Airlines.Views
{
    public partial class PassengerInfoWindow : Window
    {
        public PassengerInfo PassengerData { get; private set; }
        private int _passengerNumber;

        public PassengerInfoWindow(int passengerNumber)
        {
            InitializeComponent();
            _passengerNumber = passengerNumber;
            txtTitle.Text = $"ПАССАЖИР {passengerNumber}";
            LoadCountries();
        }

        private void LoadCountries()
        {
            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand("SELECT ID, Name FROM Countries ORDER BY Name", conn);
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    var countries = new List<CountryItem>();
                    while (reader.Read())
                    {
                        countries.Add(new CountryItem { ID = reader.GetInt32(0), Name = reader.GetString(1) });
                    }
                    cmbCountry.ItemsSource = countries;
                    if (countries.Count > 0)
                        cmbCountry.SelectedIndex = 0;
                }
            }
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

        private bool IsValidAge(DateTime? birthDate)
        {
            if (!birthDate.HasValue) return false;
            int age = DateTime.Now.Year - birthDate.Value.Year;
            if (birthDate.Value > DateTime.Now.AddYears(-age)) age--;
            return age >= 18 && age <= 100;
        }

        private bool ValidateFields()
        {
            bool isValid = true;

            lblFirstNameError.Visibility = Visibility.Collapsed;
            lblLastNameError.Visibility = Visibility.Collapsed;
            lblBirthError.Visibility = Visibility.Collapsed;
            lblPassportError.Visibility = Visibility.Collapsed;
            lblPhoneError.Visibility = Visibility.Collapsed;
            lblCountryError.Visibility = Visibility.Collapsed;

            if (!IsValidName(txtFirstName.Text))
            {
                lblFirstNameError.Text = "Имя: только буквы (2-50 символов)";
                lblFirstNameError.Visibility = Visibility.Visible;
                isValid = false;
            }

            if (!IsValidName(txtLastName.Text))
            {
                lblLastNameError.Text = "Фамилия: только буквы (2-50 символов)";
                lblLastNameError.Visibility = Visibility.Visible;
                isValid = false;
            }

            if (!dpBirthDate.SelectedDate.HasValue)
            {
                lblBirthError.Text = "Выберите дату рождения";
                lblBirthError.Visibility = Visibility.Visible;
                isValid = false;
            }
            else if (!IsValidAge(dpBirthDate.SelectedDate))
            {
                lblBirthError.Text = "Возраст должен быть от 18 до 100 лет";
                lblBirthError.Visibility = Visibility.Visible;
                isValid = false;
            }

            if (!IsValidPassport(txtPassport.Text))
            {
                lblPassportError.Text = "Паспорт: 5-20 букв и цифр";
                lblPassportError.Visibility = Visibility.Visible;
                isValid = false;
            }

            if (!IsValidPhone(txtPhone.Text))
            {
                lblPhoneError.Text = "Телефон: цифры, +, -, (, ) (5-20 знаков)";
                lblPhoneError.Visibility = Visibility.Visible;
                isValid = false;
            }

            if (cmbCountry.SelectedItem == null)
            {
                lblCountryError.Text = "Выберите гражданство";
                lblCountryError.Visibility = Visibility.Visible;
                isValid = false;
            }

            return isValid;
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateFields())
                return;

            PassengerData = new PassengerInfo
            {
                FirstName = txtFirstName.Text.Trim(),
                LastName = txtLastName.Text.Trim(),
                BirthDate = dpBirthDate.SelectedDate.Value,
                Passport = txtPassport.Text.Trim(),
                Phone = txtPhone.Text.Trim(),
                CountryId = ((CountryItem)cmbCountry.SelectedItem).ID,
                CountryName = ((CountryItem)cmbCountry.SelectedItem).Name
            };

            this.DialogResult = true;
            this.Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }

        public class PassengerInfo
        {
            public string FirstName { get; set; }
            public string LastName { get; set; }
            public DateTime BirthDate { get; set; }
            public string Passport { get; set; }
            public string Phone { get; set; }
            public int CountryId { get; set; }
            public string CountryName { get; set; }
        }

        private class CountryItem
        {
            public int ID { get; set; }
            public string Name { get; set; }
        }
    }
}