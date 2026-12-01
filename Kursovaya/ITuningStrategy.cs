using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Kursovaya
{
    /// <summary>
    /// Интерфейс для тюнера
    /// </summary>
    public interface ITuningStrategy
    {
        string Name { get; }

        Dictionary<string, double> GetTargetNotes();
    }
}
