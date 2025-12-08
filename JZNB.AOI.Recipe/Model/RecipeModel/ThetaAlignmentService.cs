using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Recipe.Model
{
    public class ThetaAlignmentService
    {
        WaferThetaAlignment WaferThetaAlignment;

        public ThetaAlignmentService(WaferThetaAlignment waferThetaAlignment)
        {
            WaferThetaAlignment = waferThetaAlignment;
        }

        public double GetAlignmentAngle(double waferTheta)
        {
            return 0;
        }

    }
}
