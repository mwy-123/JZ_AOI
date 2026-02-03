using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using JZNB.AOI.Model.Light;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;

namespace JZNB.AOI.Globals.Camera.Adapter
{
    /// <summary>
    /// 相机参数接口
    /// </summary>
    public interface ICameraConfig
    {
        #region 基本参数
        /// <summary>
        /// 用户自定义ID
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 提供给内部识别是那个相机
        /// </summary>
        public CameraType CameraType { get; set; }

        /// <summary>
        /// 设备ID
        /// </summary>
        public string DeviceId { get; set; }
        /// <summary>
        /// 厂商名称
        /// </summary>
        public string VendorName { get; set; }

        /// <summary>
        /// 型号名称
        /// </summary>
        public string ModelName { get; set; }

        /// <summary>
        /// 序列号
        /// </summary>
        public string SerialNumber { get; set; }

        /// <summary>
        /// 设备版本
        /// </summary>
        public string DeviceVersion { get; set; }

        /// <summary>
        /// 显示名称
        /// </summary>
        public string DisplayName { get; set; }

        /// <summary>
        /// 连接类型
        /// </summary>
        public ConnectionType ConnectionType { get; set; }

        /// <summary>
        /// 传输层类型 (CXP/CL等)
        /// </summary>
        public string TransportLayerType { get; set; }

        /// <summary>
        /// 采集卡索引
        /// </summary>
        public uint CardIndex { get; set; }

        /// <summary>
        /// 相机索引
        /// </summary>
        public uint CameraIndex { get; set; }

        /// <summary>
        /// 是否可用
        /// </summary>
        public bool IsAvailable { get; set; }

        /// <summary>
        /// 访问状态
        /// </summary>
        public uint AccessStatus { get; set; }

        #endregion

        #region 图片参数

        /// <summary>
        /// 图像宽度
        /// </summary>
        double Width { get; set; }

        /// <summary>
        /// 图像高度
        /// </summary>
        double Height { get; set; }

        /// <summary>
        /// X偏移
        /// </summary>
        long OffsetX { get; set; }

        /// <summary>
        /// Y偏移
        /// </summary>
        long OffsetY { get; set; }

        /// <summary>
        /// 像素格式
        /// </summary>
        PixelFmat PixelFmat { get; set; }

        /// <summary>
        /// 采集帧率
        /// </summary>
        public double FrameRate { get; set; } 


        /// <summary>
        /// 图像显示是否需要X方向翻转
        /// </summary>
        public bool IsXFlip { get; set; }


        /// <summary>
        /// 图像显示是否需要Y方向翻转
        /// </summary>
        public bool IsYFlip { get; set; }
        #endregion

        #region 曝光与增益

        /// <summary>
        /// 曝光时间(微秒)
        /// </summary>
        double ExposureTime { get; set; }

        /// <summary>
        /// 增益
        /// </summary>
        double Gain { get; set; }

        #endregion

        #region 触发设置

        /// <summary>
        /// 触发模式
        /// </summary>
        TriggerMode TriggerMode { get; set; }

        /// <summary>
        /// 触发源
        /// </summary>
        TriggerSource TriggerSource { get; set; }

        /// <summary>
        /// 触发激活方式
        /// </summary>
        LineInverter LineInverter { get; set; }

        /// <summary>
        /// 触发周期(微秒)
        /// <para>默认10000us = 100FPS</para>
        /// </summary>
        public double DeviceFramePeriod { get; set; }

        /// <summary>
        /// 采集模式
        /// </summary>
        public CollectMode CollectMode { get; set; }
        #endregion

        #region 采集卡配置
        /// <summary>
        /// 固件模式
        /// <para>"AAAA" - 一卡一相机模式（默认）</para>
        /// <para>"AABB" - 一卡两相机模式</para>
        public string FirmwareMode { get; set; }

        /// <summary>
        /// 链路配置
        /// <para>"Auto" - 自动配置（默认）</para>
        /// <para>"Default" - 默认模式，强连接根数检查</para>
        /// </summary>
        public string LinkConfiguration { get; set; }

        /// <summary>
        /// 采集缓冲区数量
        /// </summary>
        public uint BufferCount { get; set; }

        /// <summary>
        /// 曝光模式
        /// <para>false - 相机自曝光（默认，使用 ExposureTime）</para>
        /// <para>true - CXP脉宽曝光（使用 DeviceExposureTime）</para>
        /// </summary>
        public bool ExposureCxpMode { get; set; }

        /// <summary>
        /// 设备曝光时间/CXP脉宽(微秒)
        /// </summary>
        public double DeviceExposureTime { get; set; }

        /// <summary>
        /// 触发脉冲数量
        /// <para>0 = 连续触发</para>
        /// <para>1 = 单次触发（默认）</para>
        /// <para>>1 = 指定脉冲数</para>
        /// </summary>
        public long DevicePulseNumber { get; set; }

        /// <summary>
        /// 硬触发输入端口
        /// <para>CXP硬触发使用，如 "IIN11"</para>
        /// </summary>
        public string HardwareTriggerInput { get; set; }

        /// <summary>
        /// 去毛刺时间(微秒)
        /// </summary>
        public double GlitchFilterTime { get; set; }

        /// <summary>
        /// 相机IO触发源
        /// <para>相机IO硬触发使用，如 "Line0"、"Line1"</para>
        public TriggerSource CameraLineSource { get; set; }
        #endregion
    }
}
