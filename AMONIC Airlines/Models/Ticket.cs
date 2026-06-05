using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AMONIC_Airlines.Models
{
    internal class Ticket
    {
        public int ID { get; set; }
        public string BookingReference { get; set; }
        public string PassengerName { get; set; }
        public string FromAirport { get; set; }
        public string ToAirport { get; set; }
        public string FlightNumber { get; set; }
        public DateTime FlightDate { get; set; }
        public string CabinClass { get; set; }
        public decimal Price { get; set; }
        public string Phone { get; set; }
        public string PassportNumber { get; set; }
    }
}
