using JZNB.AOI.Camera.Abstractions;
using JZNB.AOI.Camera.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Camera.Models
{
    public class DahengConfig : ICameraConfig
    {
        public string SN { get; set; } = string.Empty;
        public bool Enable { get; set; }
        public string Model { get; set; } = string.Empty;
        public string Manufacturer { get; set; } = string.Empty;
        public string FirmwareVersion { get; set; } = string.Empty;
        public int Width { get; set; }
        public int Height { get; set; }
        public PixelFormat PixelFormat { get; set; }
        public int AcquisitionFrameRate { get; set; }
        public AcquisitionMode AcquisitionMode { get; set; }
        public ExposureAuto ExposureAuto { get; set; }
        public int Gain { get; set; }
        public GainAuto GainAuto { get; set; }
        public TriggerMode TriggerMode { get; set; }
        public TriggerSource TriggerSource { get; set; }
        public long ExposureTime { get; set; }
        public CameraType CameraType { get; set; }
    }
}
