
using JZNB.AOI.Camera.Manager;
using JZNB.AOI.Camera.Parameters;
using JZNB.AOI.Logging;
using JZNB.AOI.Manual.Camera;
using JZNB.AOI.Manual.MotionIO;
using JZNB.AOI.Manual.Turret;
using System;
using JZNB.AOI.Common;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Manual.ViewModels
{
    public class ManualMainUCModel
    {
        public ManualMainUCModel()
        {
            var devices = CameraManager.Instance.EnumerateAllDevices();
            LogService.Instance.Info($"发现相机数量: {devices.Count}", "ManualMainUCModel");

            foreach (var dev in devices)
            {
                LogService.Instance.Info($"相机: {dev.Name}, 类型: {dev.ConnectionType}", "ManualMainUCModel");
            }

            BopixelCameraConfig bopixelCameraConfig = new BopixelCameraConfig
             {
                Name = "Bopixel_Card0_Cam0",
                CardIndex = 1,
                CameraIndex = 0,
                ConnectionType = ConnectionType.FrameGrabber,
                IsAvailable = true
            };

            var camera = CameraManager.Instance.CreateCamera(bopixelCameraConfig);

            camera?.Connect();

            camera?.StartGrabbing();
        }
    }
}
