using JZNB.AOI.Service.Motion;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Auto.Model
{
    public class MeasureImpl : IMeasure
    {
        public bool GetPattern()
        {
            return true;
        }

        public bool RunMeasure()
        {
            return true;
        }
        IMotionService motion;
        public MeasureImpl(IMotionService motion)
        {
            
        }
    }
}
