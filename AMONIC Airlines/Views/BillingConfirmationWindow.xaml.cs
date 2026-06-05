using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;

namespace AMONIC_Airlines.Views
{
    public partial class BillingConfirmationWindow : Window
    {
        private List<PassengerDialog.PassengerDisplay> _passengers;
        private dynamic _outboundFlight;
        private dynamic _returnFlight;
        private decimal _totalAmount;
        private int _passengerCount;

        public BillingConfirmationWindow(List<PassengerDialog.PassengerDisplay> passengers, object outbound, object returnFlight, decimal totalAmount, int passengerCount)
        {
            InitializeComponent();
            _passengers = passengers;
            _outboundFlight = outbound;
            _returnFlight = returnFlight;
            _totalAmount = totalAmount;
            _passengerCount = passengerCount;

            var outboundType = _outboundFlight.GetType();
            txtOutboundInfo.Text = $"Туда: {outboundType.GetProperty("FromAirport").GetValue(_outboundFlight)} → " +
                                   $"{outboundType.GetProperty("ToAirport").GetValue(_outboundFlight)}, " +
                                   $"{outboundType.GetProperty("DateTime").GetValue(_outboundFlight)}, " +
                                   $"Рейс {outboundType.GetProperty("FlightNumber").GetValue(_outboundFlight)}";

            if (_returnFlight != null)
            {
                var returnType = _returnFlight.GetType();
                txtReturnInfo.Text = $"Обратно: {returnType.GetProperty("FromAirport").GetValue(_returnFlight)} → " +
                                     $"{returnType.GetProperty("ToAirport").GetValue(_returnFlight)}, " +
                                     $"{returnType.GetProperty("DateTime").GetValue(_returnFlight)}, " +
                                     $"Рейс {returnType.GetProperty("FlightNumber").GetValue(_returnFlight)}";
            }
            else
            {
                txtReturnInfo.Visibility = Visibility.Collapsed;
            }

            txtPassengersInfo.Text = $"Количество пассажиров: {_passengerCount}";
            txtTotalAmount.Text = _totalAmount.ToString("C");
        }

        private void BtnIssueTickets_Click(object sender, RoutedEventArgs e)
        {
            string paymentMethod = "";
            if (rbCreditCard.IsChecked == true) paymentMethod = "Банковская карта";
            else if (rbCash.IsChecked == true) paymentMethod = "Наличные";
            else if (rbVoucher.IsChecked == true) paymentMethod = "Ваучер";

            string bookingRef = GenerateBookingReference();

            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                foreach (var p in _passengers)
                {
                    SaveTicket(conn, _outboundFlight, p, bookingRef);
                    if (_returnFlight != null)
                        SaveTicket(conn, _returnFlight, p, bookingRef);
                }
            }

            MessageBox.Show($"Бронирование успешно создано!\n\nНомер бронирования: {bookingRef}\nСпособ оплаты: {paymentMethod}\nИтого: {_totalAmount:C}\nВыпущено билетов: {_passengerCount * (_returnFlight == null ? 1 : 2)}",
                          "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

            this.DialogResult = true;
            this.Close();
        }

        private void SaveTicket(SqlConnection conn, object flight, PassengerDialog.PassengerDisplay p, string refCode)
        {
            var flightType = flight.GetType();
            int scheduleId = (int)flightType.GetProperty("ID").GetValue(flight);

            SqlCommand getIdCmd = new SqlCommand("SELECT ISNULL(MAX(ID), 0) + 1 FROM Tickets", conn);
            int newTicketId = (int)getIdCmd.ExecuteScalar();

            string sql = @"INSERT INTO Tickets (ID, UserID, ScheduleID, CabinTypeID, TicketTypeID, 
                          FirstName, LastName, Phone, PassportNumber, PassportCountryID, BookingReference, Confirmed)
                          VALUES (@id, @uid, @sid, 1, 1, @fn, @ln, @ph, @pass, @cid, @ref, 1)";

            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@id", newTicketId);
                cmd.Parameters.AddWithValue("@uid", App.CurrentUserId);
                cmd.Parameters.AddWithValue("@sid", scheduleId);
                cmd.Parameters.AddWithValue("@fn", p.FirstName);
                cmd.Parameters.AddWithValue("@ln", p.LastName);
                cmd.Parameters.AddWithValue("@ph", p.Phone);
                cmd.Parameters.AddWithValue("@pass", p.Passport);
                cmd.Parameters.AddWithValue("@cid", p.CountryId);
                cmd.Parameters.AddWithValue("@ref", refCode);
                cmd.ExecuteNonQuery();
            }
        }

        private string GenerateBookingReference()
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            Random rand = new Random();

            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                while (true)
                {
                    string reference = new string(Enumerable.Repeat(chars, 6).Select(s => s[rand.Next(s.Length)]).ToArray());
                    SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM Tickets WHERE BookingReference = @ref", conn);
                    cmd.Parameters.AddWithValue("@ref", reference);
                    if ((int)cmd.ExecuteScalar() == 0)
                        return reference;
                }
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }
}