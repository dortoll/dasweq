using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AMONIC_Airlines.Models
{
    internal class Flight
    {
        public int ID { get; set; }
        public string FromAirport { get; set; }
        public string ToAirport { get; set; }
        public string DateTime { get; set; }
        public string FlightNumber { get; set; }
        public string Aircraft { get; set; }
        public string Price { get; set; }
    }
}
