
using JZNB.AOI.Common;
using JZNB.AOI.Model.Camera;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Globals.Camera
{
    /// <summary>
    /// 相机错误 / 异常事件数据
    /// </summary>
    public class CameraErrorEvents : EventArgs
    {
        /// <summary>
        /// 发生错误的相机内部定义名称
        /// </summary>
        public string CameraName { get; }

        /// <summary>
        /// 错误编码
        /// </summary>
        public int ErrorCode { get; }

        /// <summary>
        /// 错误信息描述
        /// </summary>
        public string ErrorMessage { get; }

        /// <summary>
        /// 错误发生的时间戳
        /// </summary>
        public DateTime OccurredTime { get; }

        /// <summary>
        /// 初始化错误事件数据的入口
        /// </summary>
        /// <param name="cameraName">发生错误的相机内部定义名称</param>
        /// <param name="errorCode">错误编码</param>
        /// <param name="errorMessage">错误信息描述</param>
        public CameraErrorEvents(string cameraName, int errorCode, string errorMessage)
        {
            CameraName = cameraName;
            ErrorCode = errorCode;
            ErrorMessage = errorMessage;
            OccurredTime = DateTime.Now;
        }
    }

    /// <summary>
    /// 相机状态变化事件参数
    /// </summary>
    public class CameraStatusChangedEventArgs : EventArgs
    {
        /// <summary>
        /// 状态发生变化的相机唯一标识
        /// </summary>
        public string CameraName { get; }

        /// <summary>
        /// 相机变更前的旧状态
        /// </summary>
        public CameraStatus OldStatus { get; }

        /// <summary>
        /// 相机变更后的新状态
        /// </summary>
        public CameraStatus NewStatus { get; }

        public CameraStatusChangedEventArgs(string cameraId, CameraStatus oldStatus, CameraStatus newStatus)
        {
            CameraName = cameraId;
            OldStatus = oldStatus;
            NewStatus = newStatus;
        }
    }

    /// <summary>
    /// 帧采集成功事件参数
    /// </summary>
    public class FrameGrabbedEventArgs : EventArgs
    {
        /// <summary>
        /// 采集到该帧图像的相机唯一标识
        /// </summary>
        public string CameraName { get; }

        /// <summary>
        /// 采集到的帧数据
        /// </summary>
        public FrameData Frame { get; }

        public FrameGrabbedEventArgs(string cameraId, FrameData frame)
        {
            CameraName = cameraId;
            Frame = frame;
        }
    }
}
