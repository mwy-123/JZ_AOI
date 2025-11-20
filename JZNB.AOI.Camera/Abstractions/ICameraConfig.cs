using JZNB.AOI.Camera.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Camera.Abstractions
{
    public interface ICameraConfig
    {
        /// <summary>
        /// 相机唯一标识（序列号/IP/设备ID），用于定位具体设备
        /// </summary>
        string SN { get; set; }

        /// <summary>
        /// 相机型号（如系列与具体型号）
        /// </summary>
        string Model { get; set; }

        /// <summary>
        /// 是否启用该相机
        /// </summary>
        bool Enable { get; set; }

        /// <summary>
        /// 采集图像宽度（像素）
        /// </summary>
        int Width { get; set; }

        /// <summary>
        /// 采集图像高度（像素）
        /// </summary>
        int Height { get; set; }

        /// <summary>
        /// 像素格式（如 Mono8/RGB24/BayerRG8 等），用于解码与显示
        /// </summary>
        PixelFormat PixelFormat { get; set; }

        /// <summary>
        /// 采集帧率（帧/秒，fps）
        /// </summary>
        int AcquisitionFrameRate { get; set; }

        /// <summary>
        /// 采集模式（连续采集/单帧采集）
        /// </summary>
        AcquisitionMode AcquisitionMode { get; set; }

        /// <summary>
        /// 自动曝光模式（关闭/单次/持续）
        /// </summary>
        ExposureAuto ExposureAuto { get; set; }

        /// <summary>
        /// 增益值（单位视相机而定，如 dB/相对值）
        /// </summary>
        int Gain { get; set; }

        /// <summary>
        /// 自动增益模式（关闭/单次/持续）
        /// </summary>
        GainAuto GainAuto { get; set; }

        /// <summary>
        /// 触发模式（软触发/硬触发/连续）
        /// </summary>
        TriggerMode TriggerMode { get; set; }

        /// <summary>
        /// 触发源（软件、或相机的外部触发线如 Line0/Line1）
        /// </summary>
        TriggerSource TriggerSource { get; set; }

        /// <summary>
        /// 曝光时间（微秒），在自动曝光关闭时生效
        /// </summary>
        long ExposureTime { get; set; }

        CameraType CameraType { get; set; }
    }
}
