using JJZNB.AOI.Algo;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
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
        public string ModuleName { get; set; } = "Measure";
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
            if (!GlobalData.CommonConfig.Simulation)
            {
                var cam = camera.GetCamera(CameraType.WhiteLightCamera);
                if (cam == null)
                {

                    var str = Utils.TryFindResource("CannotFindCameraStr", "Cannot Find Camera");
                    LogService.Instance.Error(str, ModuleName);
                    return false;
                }


            }
            return true;
        }
        IMotionService motion;
        ICameraService camera;
        public MeasureImpl(IMotionService motion, ICameraService camera)
        {
            this.motion = motion;
            this.camera = camera;
        }
    }
}
