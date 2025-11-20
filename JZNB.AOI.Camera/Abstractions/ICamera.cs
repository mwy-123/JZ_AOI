using JZNB.AOI.Camera.Enums;
using JZNB.AOI.Camera.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Camera.Abstractions
{
   public  interface ICamera
    {
        /// <summary>
        /// 初始化相机（加载驱动、检查设备）
        /// </summary>
        /// <returns>是否初始化成功</returns>
        bool Init();

        /// <summary>
        /// 打开相机（建立连接，准备采集）
        /// </summary>
        /// <param name="SN">相机唯一标识（如序列号、IP）</param>
        /// <returns>是否打开成功</returns>
        bool Open(string SN);

        /// <summary>
        /// 关闭相机
        /// </summary>
        /// <returns></returns>
        bool Close();

        /// <summary>
        /// 释放相机资源（彻底销毁，需重新Init才能再次使用）
        /// </summary>
        void Dispose();

        /// <summary>
        /// 获取相机状态
        /// </summary>
        /// <returns></returns>
        CameraState GetCameraState();

        /// <summary>
        /// 设置相机状态
        /// </summary>
        /// <param name="cameraState"></param>
        /// <returns></returns>
        void SetCameraState(CameraState cameraState);

        /// <summary>
        /// 开始连续采集
        /// </summary>
        void StartCapture();

        void StartCapture(CancellationToken token);

        /// <summary>
        /// 停止连续采集
        /// </summary>
        void StopCapture();

        /// <summary>
        /// 采集单帧图像（同步阻塞方式）
        /// </summary>
        /// <returns>图像数据（如Bitmap、byte[]或自定义ImageData对象）</returns>
        ImageData GrabSingleFrame();

        /// <summary>
        /// 采集单帧图像y异步
        /// </summary>
        /// <param name="token"></param>
        /// <returns></returns>
        Task<ImageData> GrabSingleFrameAsync(CancellationToken token);

        /// <summary>
        /// 注册图像采集回调（异步方式，连续采集时触发）
        /// </summary>
        /// <param name="callback">回调函数（参数为图像数据）</param>
        void RegisterFrameCallback(Action<ImageData> callback);

        /// <summary>
        /// 图像采集事件（连续采集时触发）
        /// </summary>
        event EventHandler<ImageData> FrameReceived;

        /// <summary>
        /// 注销图像采集回调
        /// </summary>
        void UnregisterFrameCallback();

        /// <summary>
        /// 获取当前采集的图像格式（如分辨率、像素格式）
        /// </summary>
        System.Windows.Media.PixelFormat GetImageFormat();

        /// <summary>
        /// 设置曝光时间（微秒）
        /// </summary>
        /// <param name="microseconds">曝光时间（需在相机支持范围内）</param>
        /// <returns>是否设置成功</returns>
        bool SetExposureTime(long microseconds);

        /// <summary>
        /// 获取当前曝光时间（微秒）
        /// </summary>
        long GetExposureTime();

        /// <summary>
        /// 设置增益（dB或相对值，根据相机支持）
        /// </summary>
        /// <param name="gainValue">增益值</param>
        /// <returns>是否设置成功</returns>
        bool SetGain(double gainValue);

        /// <summary>
        /// 获取当前增益值
        /// </summary>
        double GetGain();

        /// <summary>
        /// 设置帧率（fps）
        /// </summary>
        /// <param name="fps">帧率值</param>
        /// <returns>是否设置成功</returns>
        bool SetFrameRate(double fps);

        /// <summary>
        /// 获取当前帧率
        /// </summary>
        double GetFrameRate();

        /// <summary>
        /// 设置触发模式（软触发/硬触发/连续模式）
        /// </summary>
        /// <param name="triggerMode">触发模式枚举</param>
        /// <returns>是否设置成功</returns>
        bool SetTriggerMode(TriggerMode triggerMode);

        /// <summary>
        /// 发送软触发信号（仅在软触发模式下有效）
        /// </summary>
        void SendSoftwareTrigger();

        /// <summary>
        /// 获取相机基本信息（型号、序列号、固件版本等）
        /// </summary>
        ICameraConfig GetCameraInfo();

        /// <summary>
        /// 注册相机状态变化回调（如断开连接、错误发生）
        /// </summary>
        /// <param name="callback">回调函数（参数为状态信息）</param>
        void RegisterStatusCallback(Action<CameraState> callback);
    }
}
