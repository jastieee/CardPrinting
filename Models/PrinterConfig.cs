using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NewtonCardPrinting.Models
{
    public class PrinterConfig
    {
        // Exact Windows printer name (must match what's installed)
        public string PrinterName { get; set; } = "";

        // Single or dual sided
        public PrintSides Sides { get; set; } = PrintSides.SingleSided;

        // Copies per record row in Excel
        public int CopiesPerRecord { get; set; } = 1;
    }

    public enum PrintSides
    {
        SingleSided,
        DualSided
    }
}
