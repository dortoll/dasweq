using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;

namespace AMONIC_Airlines.Models
{
    internal class User
    {
        public int ID { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
        public int Age { get; set; }
        public bool Active { get; set; }
        public string Role { get; set; }
        public string Office { get; set; }
        public string Title { get; set; }
        public string Status => Active ? "Активен" : "Заблокирован";
        public SolidColorBrush StatusColor => Active ? new SolidColorBrush(Colors.Green) : new SolidColorBrush(Colors.Red);
    }
}
