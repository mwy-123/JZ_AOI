using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Result
{
    public class DieShiftResult
    {
        public DateTime Time { get; set; }

        public int DieNo { get; set; }

        public string Method { get; set; } = "CenterOffsetAndAngle";

        public bool Result { get; set; }

        public double DeltaXBase { get; set; }
        public double DeltaYBase { get; set; }
        public double DeltaRBase { get; set; }
        public double DeltaDistanceBase { get; set; }
        public double DeltaXRange { get; set; }
        public double DeltaYRange { get; set; }
        public double DeltaRRange { get; set; }
        public double DeltaDistanceRange { get; set; }
        public double DeltaX { get; set; }
        public double DeltaY { get; set; }
        public double DeltaR { get; set; }
        public double DeltaDistance { get; set; }
        public double XOffset { get; set; }
        public double Yoffset { get; set; }
        public double ROffset { get; set; }
        public double Distanceoffset { get; set; }

    }
}
