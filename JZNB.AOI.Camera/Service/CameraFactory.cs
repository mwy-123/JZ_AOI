using JZNB.AOI.Camera.Abstractions;
using JZNB.AOI.Camera.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Camera.Services
{
    public class CameraFactory
    {
        public static ICamera GetCameraInstance(ICameraConfig config)
        {
            CameraType cameraType = config.CameraType;
            switch (cameraType)
            {
                case CameraType.Daheng:
                    return new DaHengCamera(config);
                case CameraType.HIK:
                    return new HIKCamera(config);
                default:
                    throw new NotSupportedException($"Camera type {cameraType} is not supported.");
            }
        }
    }
}
