using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace JZNB.AOI.Manual.Camera
{
    public interface ICamera
    {
        /// <summary>
        /// 是否连接
        /// </summary>
        bool IsConnected { get; }

        /// <summary>
        /// 是否处于连续采集模式
        /// </summary>
        bool IsContinus { get; }

        /// <summary>
        /// 相机SN
        /// </summary>
        string CameraSn { get; }
        /// <summary>
        /// 相机SN
        /// </summary>
        int CameraId { get; }
        /// <summary>
        /// 根据序号打开相机
        /// </summary>
        /// <param name="Index">默认是0，只有在多相机且同个品牌下才需要使用大于0的数值</param>
        /// <returns>是否打开成功</returns>
        bool OpenCamera();

        ///// <summary>
        ///// 根据SN打开相机
        ///// </summary>
        ///// <param name="SN">要打开的相机SN</param>
        ///// <returns>是否打开成功</returns>
        //bool OpenCamera(string SN);

        /// <summary>
        /// 关闭相机
        /// </summary>
        void CloseCamera();
        /// <summary>
        /// 设置为  硬件触发模式：外界输入信号来触发拍照，帧率由外部信号频率决定
        /// </summary>
        /// <param name="IsTrigger">是否为触发模式</param>
        void SetHardwareTriggeMode();
        /// <summary>
        /// 使用硬件触发模式来开始采集
        /// </summary>
        /// <param name="ImageDele"></param>
        HImage StartGrabingByHardwareTrigger();
        /// <summary>
        /// 设置为  FreeRun模式：使用设置的帧率自由采集
        /// </summary>
        void SetFreeRunMode();

        /// <summary>
        /// 清除图像处理事件，并且停止采集(不管是硬件触发模式还是freerun模式都能停下来)
        /// </summary>
        void StopGrabber();
        /// <summary>
        /// 采集单张，一般是使用软触发来即时采集
        /// </summary>
        /// <returns></returns>
        void GrabOne();
        /// <summary>
        /// 获取某次硬件触发中收到的触发信号数量
        /// </summary>
        /// <returns></returns>
        long GetTriggerCount();


        /// <summary>
        /// 设置相机ROI
        /// </summary>
        /// <param name="Width">宽度</param>
        /// <param name="Height">高度</param>
        /// <param name="XOffset">X方向偏移量</param>
        /// <param name="YOffset">Y方向偏移量</param>
        void SetCameraROI(long Width, long Height, long XOffset = 0, long YOffset = 0);
        /// <summary>
        /// 设置曝光
        /// </summary>
        /// <param name="ExpoTime"></param>
        bool SetExposure(double ExpoTime);

        /// <summary>
        /// 设置增益
        /// </summary>
        /// <remarks>
        /// 使用中一般增益都是1，很少设置
        /// </remarks>
        /// <param name="gain"></param>
        bool SetGain(double gain);

        /// <summary>
        /// 获取相机当前的曝光以及曝光的最大、最小值
        /// </summary>
        /// <returns>0表示成功，非0表示失败</returns>
        bool GetExpTimeRange(ref double curExp);

        /// <summary>
        /// 获取相机当前的增益值以及最大、最小值
        /// </summary>
        /// <param name="curGain">当前增益值</param>
        /// <param name="minGain">最小增益值</param>
        /// <param name="maxGain">最大增益值</param>
        /// <returns>0表示成功，非0表示失败</returns>
        bool GetGainRange(ref double curGain);
        double GetProgramGain();

        void SetProgramGain(double pogramGain);

        /// <summary>
        /// 获取增益
        /// </summary>
        /// <returns></returns>
        long GetRate();

        void SetRate(double rate);
    }
}

