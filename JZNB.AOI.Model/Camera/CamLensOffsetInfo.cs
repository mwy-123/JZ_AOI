using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Camera
{
    public class CamLensOffsetInfo
    {
        public Position CameraOffset { get; set; }

        public Position LensOffset { get; set; }
    }
}
