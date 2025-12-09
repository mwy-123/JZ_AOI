using JJZNB.AOI.Algo;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Service.Camera;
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
            int outInt = 0;
            MeasureAB1.AddTest(3, 5, ref outInt);
            Console.WriteLine($"outInt=----: {outInt}");

            PositionInfo pos = new PositionInfo() { X = 100, Y = 100, Z = 0 };
            var result = motion.GoToPosition(pos);
            if (!result)
            {
                return false;
            }
     
            return true;
        }
        IMotionService motion;
        ICameraService camera;
        public MeasureImpl(IMotionService motion,ICameraService camera)
        {
            this.motion = motion;
            this.camera = camera;
        }
    }
}
