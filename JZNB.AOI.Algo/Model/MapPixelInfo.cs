using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Algo.Model
{
    public class MapPixelInfo
    {
        public double PixelX { get; set; }
        public double PixelY { get; set; }
        public double PhysicalX { get; set; }
        public double PhysicalY { get; set; }

        public int Row { get; set; }
        public int Column { get; set; }
    }
}
