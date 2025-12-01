using JZNB.AOI.Camera.Abstractions;
using JZNB.AOI.Common;
using SqlSugar;
using System;
using PixelFormat = JZNB.AOI.Common.PixelFormat;

namespace JZNB.AOI.Camera.Parameters
{
    /// <summary>
    /// Bopixel 采集卡相机配置（参考 BoPixelSSW5M6X1 优化）
    /// </summary>
    public class BopixelCameraConfig : ICameraConfig
    {
        #region 基本参数

        /// <summary>
        /// 相机ID（数据库主键）
        /// </summary>
        [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
        public int Id { get; set; }

        /// <summary>
        /// 相机自定义名称
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// 设备ID
        /// </summary>
        public string DeviceId { get; set; } = "";

        /// <summary>
        /// 厂商名称
        /// </summary>
        public string VendorName { get; set; } = "";

        /// <summary>
        /// 型号名称
        /// </summary>
        public string ModelName { get; set; } = "";

        /// <summary>
        /// 序列号
        /// </summary>
        public string SerialNumber { get; set; } = "";

        /// <summary>
        /// 设备版本
        /// </summary>
        public string DeviceVersion { get; set; } = "";

        /// <summary>
        /// 显示名称
        /// </summary>
        public string DisplayName { get; set; } = "";

        /// <summary>
        /// 连接类型
        /// </summary>
        public ConnectionType ConnectionType { get; set; } = ConnectionType.FrameGrabber;

        /// <summary>
        /// 传输层类型 (CXP/CL等)
        /// </summary>
        public string TransportLayerType { get; set; } = "CXP";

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

        #region 采集卡配置（新增）

        /// <summary>
        /// 固件模式
        /// <para>"AAAA" - 一卡一相机模式（默认）</para>
        /// <para>"AABB" - 一卡两相机模式</para>
        /// </summary>
        public string FirmwareMode { get; set; } = "AAAA";

        /// <summary>
        /// 链路配置
        /// <para>"Auto" - 自动配置（默认）</para>
        /// <para>"Default" - 默认模式，强连接根数检查</para>
        /// </summary>
        public string LinkConfiguration { get; set; } = "Auto";

        /// <summary>
        /// 基础配置文件路径（相机参数配置文件）
        /// </summary>
        public string BaseConfigFilePath { get; set; } = "";

        /// <summary>
        /// 采集缓冲区数量
        /// </summary>
        public uint BufferCount { get; set; } = 32;

        #endregion

        #region 图片参数

        /// <summary>
        /// 图像宽度
        /// </summary>
        public long Width { get; set; }

        /// <summary>
        /// 图像高度
        /// </summary>
        public long Height { get; set; }

        /// <summary>
        /// X偏移
        /// </summary>
        public long OffsetX { get; set; }

        /// <summary>
        /// Y偏移
        /// </summary>
        public long OffsetY { get; set; }

        /// <summary>
        /// 像素格式
        /// </summary>
        public PixelFormat PixelFormat { get; set; }

        #endregion

        #region 曝光与增益

        /// <summary>
        /// 曝光时间(微秒)
        /// </summary>
        public double ExposureTime { get; set; }

        /// <summary>
        /// 增益
        /// </summary>
        public double Gain { get; set; }

        /// <summary>
        /// 曝光模式
        /// <para>false - 相机自曝光（默认，使用 ExposureTime）</para>
        /// <para>true - CXP脉宽曝光（使用 DeviceExposureTime）</para>
        /// </summary>
        public bool ExposureCxpMode { get; set; } = false;

        /// <summary>
        /// 采集帧率(FPS)
        /// </summary>
        public double AcquisitionFrameRate { get; set; } = 100.0;

        /// <summary>
        /// 最小曝光时间(微秒)
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public double MinExposureTime { get; set; } = 24.0;

        /// <summary>
        /// 最大曝光时间(微秒)
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public double MaxExposureTime { get; set; } = 1000000.0;

        /// <summary>
        /// 最小增益
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public double MinGain { get; set; } = 0.0;

        /// <summary>
        /// 最大增益
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public double MaxGain { get; set; } = 140.0;

        #endregion

        #region 触发设置

        /// <summary>
        /// 触发模式
        /// </summary>
        public TriggerMode TriggerMode { get; set; }

        /// <summary>
        /// 触发源
        /// </summary>
        public TriggerSource TriggerSource { get; set; }

        /// <summary>
        /// 触发激活方式
        /// </summary>
        public TriggerActivation TriggerActivation { get; set; }

        #endregion

        #region 设备层触发参数

        /// <summary>
        /// 触发周期(微秒)
        /// <para>默认10000us = 100FPS</para>
        /// </summary>
        public double DeviceFramePeriod { get; set; } = 10000.0;

        /// <summary>
        /// 设备曝光时间/CXP脉宽(微秒)
        /// </summary>
        public double DeviceExposureTime { get; set; } = 1000.0;

        /// <summary>
        /// 触发脉冲数量
        /// <para>0 = 连续触发</para>
        /// <para>1 = 单次触发（默认）</para>
        /// <para>>1 = 指定脉冲数</para>
        /// </summary>
        public long DevicePulseNumber { get; set; } = 1;

        /// <summary>
        /// 硬触发输入端口
        /// <para>CXP硬触发使用，如 "IIN11"</para>
        /// </summary>
        public string HardwareTriggerInput { get; set; } = "IIN11";

        /// <summary>
        /// 去毛刺时间(微秒)
        /// </summary>
        public double GlitchFilterTime { get; set; } = 1.0;

        /// <summary>
        /// 相机IO触发源
        /// <para>相机IO硬触发使用，如 "Line0"、"Line1"</para>
        /// </summary>
        public string CameraLineSource { get; set; } = "Line0";

        #endregion

        #region 辅助方法

        /// <summary>
        /// 获取相机唯一标识
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public string UniqueId => $"Bopixel_Card{CardIndex}_Cam{CameraIndex}";

        /// <summary>
        /// 克隆配置
        /// </summary>
        public BopixelCameraConfig Clone()
        {
            return new BopixelCameraConfig
            {
                Id = this.Id,
                Name = this.Name,
                DeviceId = this.DeviceId,
                VendorName = this.VendorName,
                ModelName = this.ModelName,
                SerialNumber = this.SerialNumber,
                DeviceVersion = this.DeviceVersion,
                DisplayName = this.DisplayName,
                ConnectionType = this.ConnectionType,
                TransportLayerType = this.TransportLayerType,
                CardIndex = this.CardIndex,
                CameraIndex = this.CameraIndex,
                IsAvailable = this.IsAvailable,
                AccessStatus = this.AccessStatus,
                FirmwareMode = this.FirmwareMode,
                LinkConfiguration = this.LinkConfiguration,
                BaseConfigFilePath = this.BaseConfigFilePath,
                BufferCount = this.BufferCount,
                Width = this.Width,
                Height = this.Height,
                OffsetX = this.OffsetX,
                OffsetY = this.OffsetY,
                PixelFormat = this.PixelFormat,
                ExposureTime = this.ExposureTime,
                Gain = this.Gain,
                ExposureCxpMode = this.ExposureCxpMode,
                AcquisitionFrameRate = this.AcquisitionFrameRate,
                MinExposureTime = this.MinExposureTime,
                MaxExposureTime = this.MaxExposureTime,
                MinGain = this.MinGain,
                MaxGain = this.MaxGain,
                TriggerMode = this.TriggerMode,
                TriggerSource = this.TriggerSource,
                TriggerActivation = this.TriggerActivation,
                DeviceFramePeriod = this.DeviceFramePeriod,
                DeviceExposureTime = this.DeviceExposureTime,
                DevicePulseNumber = this.DevicePulseNumber,
                HardwareTriggerInput = this.HardwareTriggerInput,
                GlitchFilterTime = this.GlitchFilterTime,
                CameraLineSource = this.CameraLineSource
            };
        }

        /// <summary>
        /// 创建默认配置
        /// </summary>
        public static BopixelCameraConfig CreateDefault(uint cardIndex, uint cameraIndex, string? name = null)
        {
            return new BopixelCameraConfig
            {
                Name = name ?? $"Bopixel_Card{cardIndex}_Cam{cameraIndex}",
                CardIndex = cardIndex,
                CameraIndex = cameraIndex,
                ConnectionType = ConnectionType.FrameGrabber,
                TransportLayerType = "CXP",
                IsAvailable = true,
                FirmwareMode = "AAAA",
                LinkConfiguration = "Auto",
                BufferCount = 32,
                ExposureTime = 1000.0,
                Gain = 0.0,
                AcquisitionFrameRate = 100.0,
                TriggerMode = TriggerMode.Off,
                TriggerSource = TriggerSource.Software,
                TriggerActivation = TriggerActivation.RisingEdge,
                DeviceFramePeriod = 10000.0,
                DeviceExposureTime = 1000.0,
                DevicePulseNumber = 1
            };
        }

        #endregion
    }
}