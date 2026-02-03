using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Motion;
using OpenCvSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Globals.Motion
{
    public class PublicPosition
    {
        private static Position? loadingWaferPosition = null;
        public static Position LoadingWaferPosition
        {
            get
            {
                CommonPosition? loadPosition = GlobalData.CommonPositions!.FirstOrDefault(p => p.Name == "上料位");
                if (loadPosition != null)
                {
                    loadingWaferPosition = new Position
                    {
                        X = loadPosition!.X,
                        Y = loadPosition.Y,
                        Z = loadPosition!.Z,
                        Theta = loadPosition.R
                    };
                }
                return loadingWaferPosition!;
            }
        }
    }
}
