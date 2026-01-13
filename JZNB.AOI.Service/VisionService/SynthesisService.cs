using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.Sensor;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.VisionService
{
    public class SynthesisService
    {
        IHeightMeasureSensorService _heightMeasureSensorService;
        ICameraService _cameraService;
        IMotionService _motionService;
        public SynthesisService()
        {
            _heightMeasureSensorService = NavContainer.NavService.Services.GetService<IHeightMeasureSensorService>();
            _cameraService = NavService.Services?.GetService<ICameraService>();
            _motionService = NavService.Services?.GetService<IMotionService>();
        }

        private void RunGrabAllPosition(string cameraKey)
        {
            var grabCamera = _cameraService.GetCamera(cameraKey);
            //grabCamera.
        }
        public static Position3D GetOffsetByKey(string targetCameraKey, string tagretLensKey, string oldCameraKey , string oldLensKey)
        {

            SystemCaliData systemCaliData = GlobalData.SystemCaliData;
            var res = new Position3D();
            var targetPos = new Position3D();   
            var oldPos = new Position3D();
            try
            {
                targetPos = systemCaliData.GetCaliPos(targetCameraKey, tagretLensKey);
                oldPos = systemCaliData.GetCaliPos(oldCameraKey, oldLensKey);
            }
            catch (Exception)
            {
                return res;
            }

            res.X = oldPos.X - targetPos.X;
            res.Y = oldPos.Y - targetPos.Y;
            res.Z = oldPos.Z - targetPos.Z;
            return res;
        }
        // 减
        public static Position3D GetOffsetHeighMeasure(string cameraKey, string lensKey)
        {
            ///
            ///        public static Position3D White10X = new Position3D(42.6015, 237.9857, -33.184);
        //public static Position3D HeightMeasurePos = new Position3D(42.6015, 173.2717, -33.184);
            SystemCaliData systemCaliData = GlobalData.SystemCaliData;
            var heightPos = systemCaliData.GetCalisohPos().MarkPosition;
            var cameraPos = systemCaliData.GetCaliPos(cameraKey, lensKey);
            var offset = new Position3D();
            offset.X = cameraPos.X - heightPos.X;
            offset.Y = cameraPos.Y - heightPos.Y;
            offset.Z = cameraPos.Z - heightPos.Z;
          // offset.Z =  heightPos.Z;



            return offset;
        }

        public static Position3D GetCameraLensZ(string cameraKey, string lensKey)
        {
            SystemCaliData systemCaliData = GlobalData.SystemCaliData;
            Position3D cameraPos = systemCaliData.GetCaliPos(cameraKey, lensKey);
            return cameraPos;
        }

        public static double GetHeightMeasureBaseValue ()
        {

             return GlobalData.SystemCaliData.Soh.BaseValue;
        }

        public static bool ChangeLens(string cameraKey, string lensKey)
        {
            var _cameraService = NavService.Services?.GetService<ICameraService>();
            try
            {
                var cameara = _cameraService.GetCamera(cameraKey);
                if(cameara.MFTurret.TurretConfig.CurrentLens.Name == lensKey)
                {
                    return true;
                }
                return _cameraService.SwitchToLens(cameraKey, lensKey);
            }
            catch (Exception e)
            {
                LogService.Instance.Error(e.ToString(), "ChangeLens");
                return false;
            }
        }
    }
}
