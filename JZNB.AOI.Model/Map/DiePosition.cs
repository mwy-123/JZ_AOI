using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Map
{
    public class DiePosition
    {
        public int Row { get; set; }
        public int Column { get; set; }
        public string DieId { get; set; }

        public double IdealX { get; set; }
        public double IdealY { get; set; }
        public double ActualX { get; set; }
        public double ActualY { get; set; }

        public double Deviation { get; private set; }


        public DiePosition(int row, int col, double idealX, double idealY,
                          double actualX, double actualY)
        {
            Row = row;
            Column = col;
            DieId = $"({row},{col})";
            IdealX = idealX;
            IdealY = idealY;
            ActualX = actualX;
            ActualY = actualY;
            CalculateDeviation();
        }

        private void CalculateDeviation()
        {
            Deviation = Math.Sqrt(Math.Pow(ActualX - IdealX, 2) + Math.Pow(ActualY - IdealY, 2));
        }

    }
}
