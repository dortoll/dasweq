using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace AMONIC_Airlines
{
    public static class DatabaseHelper
    {

         public static string ConnString = @"Server=localhost;Database=amoAirliness;Trusted_Connection=True;TrustServerCertificate=True;";


        public static SqlConnection GetConnection()
        {
            return new SqlConnection(ConnString);
        }

        public static string GetMD5(string input)
        {
            using (MD5 md5 = MD5.Create())
            {
                byte[] hash = md5.ComputeHash(Encoding.UTF8.GetBytes(input));
                StringBuilder sb = new StringBuilder();
                foreach (byte b in hash)
                    sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }
        public static bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }

        public static bool IsValidName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return false;
            return Regex.IsMatch(name, @"^[a-zA-Zа-яА-ЯёЁ\s\-]{2,50}$");
        }

        public static bool IsValidPhone(string phone)
        {
            if (string.IsNullOrWhiteSpace(phone)) return false;
            return Regex.IsMatch(phone, @"^[\d\s\-+\(\)]{5,20}$");
        }

        public static bool IsValidPassport(string passport)
        {
            if (string.IsNullOrWhiteSpace(passport)) return false;
            return Regex.IsMatch(passport, @"^[A-Za-z0-9]{5,20}$");
        }

        public static bool IsValidPassword(string password)
        {
            if (string.IsNullOrWhiteSpace(password)) return false;
            return password.Length >= 4;
        }
    }
}

