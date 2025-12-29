using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Map
{
    public class MapEntity
    {
        public string Device { get; set; } = "";

        public string Lot { get; set; } = "";

        public string WaferID { get; set; } = "";

        public NotchDirection Notch { get; set; }

        public int RowCount { get; set; }
        public int ColCount { get; set; }

        public string BCEQU { get; set; } = "";

        public int REFPX { get; set; }
        public int REFPY { get; set; }

        public string DUTMS { get; set; } = "";

        public int DieCount { get; set; }
        public double DieWidth { get; set; }
        public double DieHeight { get; set; }
        public double InnerDiameter { get; set; }
        public double WaferDiameter { get; set; }
        public int HorizontalEdgeLoss { get; set; }
        public int VerticalEdgeLoss { get; set; }

        public string Comment { get; set; } = "";


        public List<List<MapDie>>? DieMaps { get; set; }
    }
}
