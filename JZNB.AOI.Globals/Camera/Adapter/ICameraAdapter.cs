using JZNB.AOI.Common;
using JZNB.AOI.Model.Camera;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace JZNB.AOI.Globals.Camera.Adapter
{
    /// <summary>
    /// SDK适配器接口
    /// </summary>
    public interface ICameraAdapter : IDisposable
    {
        bool IsOpen { get; }

        /// <summary>
        /// 适配器名称
        /// </summary>
        string AdapterName { get; }

        /// <summary>
        /// 是否已初始化
        /// </summary>
        bool IsInitialized { get; }

        /// <summary>
        /// 初始化适配器
        /// </summary>
        bool Initialize();

        /// <summary>
        /// 释放适配器
        /// </summary>
        void Shutdown();

        /// <summary>
        /// 打开设备
        /// </summary>
        bool Open();

        /// <summary>
        /// 关闭设备
        /// </summary>
        bool Close();

        /// <summary>
        /// 开始采集
        /// </summary>
        bool StartCapture(uint bufferCount, Action<FrameData> frameCallback);

        /// <summary>
        /// 停止采集
        /// </summary>
        bool StopCapture();

        /// <summary>
        /// 软触发
        /// </summary>
        bool SoftwareTrigger();

        /// <summary>
        /// 设置整型参数
        /// </summary>
        bool SetInteger(string feature, long value, ParameterLevel level = ParameterLevel.Camera);

        /// <summary>
        /// 获取整型参数
        /// </summary>
        bool GetInteger(string feature, out long value, ParameterLevel level = ParameterLevel.Camera);

        /// <summary>
        /// 设置浮点参数
        /// </summary>
        bool SetFloat(string feature, double value, ParameterLevel level = ParameterLevel.Camera);

        /// <summary>
        /// 获取浮点参数
        /// </summary>
        bool GetFloat(string feature, out double value, ParameterLevel level = ParameterLevel.Camera);

        /// <summary>
        /// 设置字符串参数
        /// </summary>
        bool SetString(string feature, string value, ParameterLevel level = ParameterLevel.Camera);

        /// <summary>
        /// 获取字符串参数
        /// </summary>
        bool GetString(string feature, out string value, ParameterLevel level = ParameterLevel.Camera);

        /// <summary>
        /// 执行命令
        /// </summary>
        bool ExecuteCommand(string command, ParameterLevel level = ParameterLevel.Device);

        /// <summary>
        /// 从文件加载参数
        /// </summary>
        bool LoadParametersFromFile(string filePath, ParameterLevel level);

        /// <summary>
        /// 获取最后错误信息
        /// </summary>
        string GetLastError();

        /// <summary>
        /// 清除回调引用
        /// </summary>
        public void ReleaseCallback();

        /// <summary>
        /// 订阅帧回调
        /// </summary>
        public void SubscribeCallback();

        /// <summary>
        /// 设置曝光
        /// </summary>
        /// <param name="exposureUs"></param>
        /// <returns></returns>
        public bool SetExposureTime(double exposureUs);

        /// <summary>
        /// 获取曝光时间（根据曝光模式自动选择）
        /// </summary>
        public bool GetExposureTime(out double exposureUs);
    }
}
