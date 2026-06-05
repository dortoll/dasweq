using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;

namespace AMONIC_Airlines.Views
{
    public partial class PassengerDialog : Window
    {
        private int _passengerCount;
        private dynamic _outboundFlight;
        private dynamic _returnFlight;
        private ObservableCollection<PassengerDisplay> _passengers = new ObservableCollection<PassengerDisplay>();
        private int _nextNumber = 1;

        public PassengerDialog(int count, object outbound, object returnFlight)
        {
            InitializeComponent();
            _passengerCount = count;
            _outboundFlight = outbound;
            _returnFlight = returnFlight;

            var outboundType = _outboundFlight.GetType();
            txtFlightInfo.Text = $"Рейс туда: {outboundType.GetProperty("FromAirport").GetValue(_outboundFlight)} → " +
                                 $"{outboundType.GetProperty("ToAirport").GetValue(_outboundFlight)}, " +
                                 $"{outboundType.GetProperty("DateTime").GetValue(_outboundFlight)}, " +
                                 $"Рейс {outboundType.GetProperty("FlightNumber").GetValue(_outboundFlight)}";

            if (_returnFlight != null)
            {
                var returnType = _returnFlight.GetType();
                txtReturnInfo.Text = $"Рейс обратно: {returnType.GetProperty("FromAirport").GetValue(_returnFlight)} → " +
                                     $"{returnType.GetProperty("ToAirport").GetValue(_returnFlight)}, " +
                                     $"{returnType.GetProperty("DateTime").GetValue(_returnFlight)}, " +
                                     $"Рейс {returnType.GetProperty("FlightNumber").GetValue(_returnFlight)}";
            }

            lvPassengers.ItemsSource = _passengers;
        }

        private void BtnAddPassenger_Click(object sender, RoutedEventArgs e)
        {
            if (_passengers.Count >= _passengerCount)
            {
                MessageBox.Show($"Максимум пассажиров: {_passengerCount}", "Предупреждение");
                return;
            }

            PassengerInfoWindow infoWindow = new PassengerInfoWindow(_nextNumber);
            infoWindow.Owner = this;

            if (infoWindow.ShowDialog() == true)
            {
                _passengers.Add(new PassengerDisplay
                {
                    Number = _nextNumber,
                    FirstName = infoWindow.PassengerData.FirstName,
                    LastName = infoWindow.PassengerData.LastName,
                    Passport = infoWindow.PassengerData.Passport,
                    Phone = infoWindow.PassengerData.Phone,
                    Country = infoWindow.PassengerData.CountryName,
                    BirthDate = infoWindow.PassengerData.BirthDate,
                    CountryId = infoWindow.PassengerData.CountryId
                });
                _nextNumber++;
            }
        }

        private decimal CalculateTotalAmount()
        {
            decimal total = 0;

            var outboundType = _outboundFlight.GetType();
            string outboundPriceStr = outboundType.GetProperty("Price").GetValue(_outboundFlight).ToString();
            decimal outboundPrice = decimal.Parse(outboundPriceStr, System.Globalization.NumberStyles.Currency);
            total += outboundPrice * _passengers.Count;

            if (_returnFlight != null)
            {
                var returnType = _returnFlight.GetType();
                string returnPriceStr = returnType.GetProperty("Price").GetValue(_returnFlight).ToString();
                decimal returnPrice = decimal.Parse(returnPriceStr, System.Globalization.NumberStyles.Currency);
                total += returnPrice * _passengers.Count;
            }

            return total;
        }

        private void BtnConfirm_Click(object sender, RoutedEventArgs e)
        {
            if (_passengers.Count == 0)
            {
                MessageBox.Show("Добавьте хотя бы одного пассажира", "Предупреждение");
                return;
            }

            if (_passengers.Count != _passengerCount)
            {
                MessageBox.Show($"Необходимо добавить {_passengerCount} пассажира(ов). Добавлено: {_passengers.Count}", "Предупреждение");
                return;
            }

            decimal totalAmount = CalculateTotalAmount();

            BillingConfirmationWindow billingWindow = new BillingConfirmationWindow(
                _passengers.ToList(), _outboundFlight, _returnFlight, totalAmount, _passengers.Count);
            billingWindow.Owner = this;
            billingWindow.ShowDialog();

            this.Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        public class PassengerDisplay
        {
            public int Number { get; set; }
            public string FirstName { get; set; }
            public string LastName { get; set; }
            public string Passport { get; set; }
            public string Phone { get; set; }
            public string Country { get; set; }
            public DateTime BirthDate { get; set; }
            public int CountryId { get; set; }
        }
    }
}