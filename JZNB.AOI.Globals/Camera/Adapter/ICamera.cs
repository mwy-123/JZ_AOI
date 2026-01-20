using JZNB.AOI.Common;
using JZNB.AOI.Globals.Light;
using JZNB.AOI.Globals.Turret;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.ROI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Globals.Camera.Adapter
{
    /// <summary>
    /// 相机核心接口
    /// </summary>
    public interface ICamera : IDisposable
    {
        /// <summary>
        /// 相机参数配置
        /// </summary>
        ICameraConfig Config { get; set; }

        /// <summary>
        /// 适配器接口
        /// </summary>
        ICameraAdapter Adapter { get; set; }
        /// <summary>
        /// 相机状态
        /// </summary>
        CameraStatus Status { get; set; }

        /// <summary>
        /// 光源操作对象
        /// </summary>
        ILightControl? LightControl { get; set; }

        /// <summary>
        /// 光源是否支持触发模式
        /// </summary>
        bool SupportsTriggerMode { get; }

        /// <summary>
        /// 光源获取触发模式（如果支持）
        /// </summary>
        ITriggerModeLight? TriggerModeLight { get; }


        MFTurret? MFTurret { get; set; }

        /// <summary>
        /// 是否已连接
        /// </summary>
        bool IsConnected { get; set; }

        /// <summary>
        /// 是否正在采集
        /// </summary>
        bool IsGrabbing { get;}

        /// <summary>
        /// 连接相机
        /// </summary>
        bool Connect();

        /// <summary>
        /// 断开连接
        /// </summary>
        bool Disconnect();

        /// <summary>
        /// 开始采集
        /// </summary>
        bool StartGrabbing();

        /// <summary>
        /// 停止采集
        /// </summary>
        bool StopGrabbing();

        /// <summary>
        /// 软触发一次
        /// </summary>
        bool TriggerOnce();

        FrameData? GrabOne(int timeout);

        bool StartIOGrab();

        string GetKey();

        RoiItem? GetRoiItem();

        /// <summary>
        /// 图像帧到达事件
        /// </summary>
        event EventHandler<FrameData>? FrameArrived;

        /// <summary>
        /// 状态变化事件
        /// </summary>
        event EventHandler<CameraStatus>? StatusChanged;

        /// <summary>
        /// 错误事件
        /// </summary>
        event EventHandler<CameraErrorEvents>? ErrorOccurred;

        /// <summary>
        /// 带索引的帧到达事件（用于硬触发排序）
        /// </summary>
        public event EventHandler<KeyValuePair<DieLocaInfo, FrameData>>? IndexedFrameArrived;
    }
}
