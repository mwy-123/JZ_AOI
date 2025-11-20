using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Camera.Enums
{
    /// <summary>
    /// 相机类型（选择具体驱动实现）
    /// </summary>
    public enum CameraType
    {
        /// <summary>
        /// 海康（Hikvision）相机
        /// </summary>
        HIK,

        /// <summary>
        /// 大恒（Daheng/Galaxy）相机
        /// </summary>
        Daheng,
    }

    /// <summary>
    /// 相机状态（生命周期状态机）
    /// </summary>
    public enum CameraState
    {
        /// <summary>
        /// 未初始化（尚未调用 Init）
        /// </summary>
        Uninitialized,

        /// <summary>
        /// 已初始化（已加载驱动与完成必要设置）
        /// </summary>
        Initialized,

        /// <summary>
        /// 已打开（与设备建立连接，可采集）
        /// </summary>
        Opened,

        /// <summary>
        /// 错误（发生异常或不可恢复故障）
        /// </summary>
        Error
    }

    /// <summary>
    /// 触发模式（采集触发方式）
    /// </summary>
    public enum TriggerMode
    {
        /// <summary>
        /// 软触发模式（软件命令触发采集）
        /// </summary>
        Software,

        /// <summary>
        /// 硬触发模式（外部 IO 信号触发）
        /// </summary>
        Hardware,

        /// <summary>
        /// 连续采集模式（自由运行不需触发）
        /// </summary>
        Continuous
    }

    /// <summary>
    /// 自动曝光模式
    /// </summary>
    public enum ExposureAuto
    {
        /// <summary>
        /// 关闭自动曝光（固定曝光时间）
        /// </summary>
        Off,
        /// <summary>
        /// 单次自动曝光（调整一次后固定）
        /// </summary>
        Once,

        /// <summary>
        /// 持续自动曝光（根据场景动态调整）
        /// </summary>
        Continuous
    }

    /// <summary>
    /// 像素格式
    /// </summary>
    public enum PixelFormat
    {
        /// <summary>
        /// 单通道 8 位灰度（每像素 8bit）
        /// </summary>
        Mono8,
        /// <summary>
        /// 单通道 10 位灰度（每像素 10bit，常以 16 位对齐存储）
        /// </summary>
        Mono10,
        /// <summary>
        /// 单通道 12 位灰度（每像素 12bit，常以 16 位对齐存储）
        /// </summary>
        Mono12,
        /// <summary>
        /// 三通道 8 位 RGB（24bit，顺序为 R、G、B）
        /// </summary>
        RGB24,
        /// <summary>
        /// Bayer RG 8 位（RAW 彩色，需去拜耳转换为 RGB）
        /// </summary>
        BayerRG8,
        /// <summary>
        /// Bayer RG 10 位（RAW 彩色 10bit，对齐存储）
        /// </summary>
        BayerRG10,
        /// <summary>
        /// Bayer RG 12 位（RAW 彩色 12bit，对齐存储）
        /// </summary>
        BayerRG12
    }


    /// <summary>
    /// 采集模式（连续/单帧）
    /// </summary>
    public enum AcquisitionMode
    {
        /// <summary>
        /// 连续采集（自由运行）
        /// </summary>
        Continuous,

        /// <summary>
        /// 单帧采集（一次一帧）
        /// </summary>
        SingleFrame
    }

    /// <summary>
    /// 自动增益模式
    /// </summary>
    public enum GainAuto
    {
        /// <summary>
        /// 关闭自动增益（固定增益）
        /// </summary>
        Off,
        /// <summary>
        /// 单次自动增益（调整一次后固定）
        /// </summary>
        Once,
        /// <summary>
        /// 持续自动增益（根据场景动态调整）
        /// </summary>
        Continuous
    }

    /// <summary>
    /// 触发源（软触发或外部线路）
    /// </summary>
    public enum TriggerSource
    {
        /// <summary>
        /// 软件命令触发
        /// </summary>
        Software,
        /// <summary>
        /// 外部触发线 Line0
        /// </summary>
        Line0,
        /// <summary>
        /// 外部触发线 Line1
        /// </summary>
        Line1,
    }
}
