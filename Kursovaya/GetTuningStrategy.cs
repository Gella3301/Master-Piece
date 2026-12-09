using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Kursovaya
{
    /// <summary>
    /// Класс , содержащий в себе данные стандартного строя гитары (для тюнера)
    /// </summary>
    public class GetTuningStrategy : ITuningStrategy
    {
        public string Name => "Гитара с классическим строем (EADGBE)";

        public Dictionary<string, double> GetTargetNotes()
        {
            return new Dictionary<string, double>
            {
                { "E2", 82.41 },
                { "A2", 110.00 },
                { "D3", 146.83 },
                { "G3", 196.00 },
                { "B3", 246.94 },
                { "E4", 329.63 }
            };
        }
    }
}
