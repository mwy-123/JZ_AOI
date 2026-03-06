using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Recipe
{
    public class HeightMeasureOffsetInfo
    {
        public string Name { get; set; }
        public string CameraKey { get; set; }
        public string LensKey { get; set; }
        public Position3D Offset { get; set; }
        public double BaseValue { get; set; }
        public double MeasureHeight { get; set; }

        public HeightMeasureOffsetInfo()
        {
            CameraKey = "";
            LensKey = "";
            Offset = new Position3D();
            BaseValue = 0;
            MeasureHeight = 0;
        }
        public HeightMeasureOffsetInfo(string cameraKey, string lensKey, Position3D offset, double baseValue,double measureHeight)
        {
            CameraKey = cameraKey;
            LensKey = lensKey;
            Offset = offset;
            BaseValue = baseValue;
            MeasureHeight = measureHeight;
        }

        public override string ToString()
        {
            return Name.ToString();
        }
    }
}
