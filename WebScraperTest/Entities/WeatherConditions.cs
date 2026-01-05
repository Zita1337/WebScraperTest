using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WebScraperTest.Entities {
    public class WeatherConditions {
        public String Location { get; set; }
        public String CurrentTemperature { get; set; }
        public String DayTemperature { get; set; }
        public String NightTemperature { get; set; }
        public String Condition { get; set; }
        public WeatherConditions() { }
    }
}
