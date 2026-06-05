using System;
using System.Data.SqlClient;
using System.Windows;

namespace AMONIC_Airlines.Views
{
    public partial class ChangeRoleDialog : Window
    {
        private int _userId;

        public ChangeRoleDialog(int userId, string firstName, string lastName, string email, string office)
        {
            InitializeComponent();
            _userId = userId;
            txtFirstName.Text = firstName;
            txtLastName.Text = lastName;
            txtEmail.Text = email;
            txtOffice.Text = office;

            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand("SELECT RoleID FROM UserRole WHERE UserID = @uid", conn);
                cmd.Parameters.AddWithValue("@uid", userId);
                int roleId = (int)cmd.ExecuteScalar();
                cmbRole.SelectedIndex = (roleId == 1) ? 1 : 0;
            }
        }

        private void BtnApply_Click(object sender, RoutedEventArgs e)
        {
            int newRoleId = cmbRole.SelectedIndex == 1 ? 1 : 2;

            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand("UPDATE UserRole SET RoleID = @rid WHERE UserID = @uid", conn);
                cmd.Parameters.AddWithValue("@rid", newRoleId);
                cmd.Parameters.AddWithValue("@uid", _userId);
                cmd.ExecuteNonQuery();
            }

            MessageBox.Show("Role updated successfully", "Success");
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