using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;

namespace AMONIC_Airlines.Models
{
    internal class Schedule
    {
        public int ID { get; set; }
        public string Date { get; set; }
        public string Time { get; set; }
        public string FromAirport { get; set; }
        public string ToAirport { get; set; }
        public string FlightNumber { get; set; }
        public string Aircraft { get; set; }
        public string EconomyPrice { get; set; }
        public string BusinessPrice { get; set; }
        public string FirstClassPrice { get; set; }
        public string Status { get; set; }
        public SolidColorBrush StatusColor => Status == "CANCELLED" ? new SolidColorBrush(Colors.Red) : new SolidColorBrush(Colors.Green);
    }
}
