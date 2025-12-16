using JZNB.AOI.Common;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.VisionService;
using OpenCvSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace JZNB.AOI.Recipe.Model
{
    public class RecipeEditViewModelBase : ViewModelBase
    {
        public MeasureRecipe _currentRecipe;

        public IntPtr _algTool = IntPtr.Zero;

        public ICameraService _cameraService;
        public IMotionService _motionService;
        public OpenCVAlgService _openCVAlgService;

        public MotionAxis _axisX;
        public MotionAxis _axisY;
        public MotionAxis _axisZ;
        public MotionAxis _axisR;

        public string GetResource(string key, string defaultValue ="")
        {
            var str = Utils.TryFindResource("CannotFindStr", "Cannot Find");
            return str;
        }

        public void UnLoadedView()
        {
            if(_algTool != IntPtr.Zero)
            {
                OpenCVAlgService.DeleteMeasureAB1(_algTool);
            }
        }
    }
}
