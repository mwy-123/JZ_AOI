using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using JZNB.AOI.Model.Light;
using System;

namespace JZNB.AOI.Globals.Light
{
    /// <summary>
    /// 光源控制统一接口 - 定义所有光源的通用操作
    /// </summary>
    public interface ILightControl : IDisposable
    {
        #region 基础属性

        /// <summary>
        /// 光源配置信息
        /// </summary>
        LightInfo LightInfo { get; set; }

        /// <summary>
        /// 光源控制状态
        /// </summary>
        LightControlInfo LightControlInfo { get; }

        /// <summary>
        /// 是否已连接
        /// </summary>
        bool IsConnected { get; }

        /// <summary>
        /// 当前亮度值
        /// </summary>
        int CurrentIntensity { get; set; }

        /// <summary>
        /// 当前开关状态
        /// </summary>
        bool CurrentIsOn { get; set; }

        /// <summary>
        /// 光源品牌
        /// </summary>
        LightBrand Brand { get; }

        #endregion

        #region 连接控制

        /// <summary>
        /// 连接光源
        /// </summary>
        void Connect();

        /// <summary>
        /// 断开连接
        /// </summary>
        void Disconnect();

        #endregion

        #region 通用控制方法

        /// <summary>
        /// 设置亮度
        /// </summary>
        void SetIntensity(int intensity);

        /// <summary>
        /// 获取亮度
        /// </summary>
        int GetIntensity();

        /// <summary>
        /// 设置开关
        /// </summary>
        void SetSwitch(bool isOn);

        /// <summary>
        /// 获取开关状态
        /// </summary>
        bool GetSwitch();

        /// <summary>
        /// 开灯
        /// </summary>
        void TurnOn();

        /// <summary>
        /// 关灯
        /// </summary>
        void TurnOff();

        /// <summary>
        /// 刷新所有状态
        /// </summary>
        void RefreshStatus();

        /// <summary>
        /// 应用当前设置
        /// </summary>
        void ApplySettings();


        /// <summary>
        /// 获取连接信息字符串
        /// </summary>
        string GetConnectionInfo();

        /// <summary>
        /// 获取状态摘要
        /// </summary>
        string GetStatusSummary();
        #endregion

        #region 事件

        /// <summary>
        /// 连接成功事件
        /// </summary>
        event Action? OnConnected;

        /// <summary>
        /// 断开连接事件
        /// </summary>
        event Action? OnDisconnected;

        /// <summary>
        /// 状态变化事件
        /// </summary>
        event Action<LightControlInfo>? OnStatusChanged;

        /// <summary>
        /// 亮度变化事件
        /// </summary>
        event Action<int>? OnIntensityChanged;

        /// <summary>
        /// 状态回调委托
        /// </summary>
        Action<LightControlInfo>? HandleLightStatus { get; set; }

        #endregion
    }

    /// <summary>
    /// 支持触发模式的光源接口
    /// </summary>
    public interface ITriggerModeLight : ILightControl
    {
        /// <summary>
        /// 当前是否为常亮模式
        /// </summary>
        bool CurrentIsNcMode { get; set; }

        /// <summary>
        /// 设置触发模式
        /// </summary>
        /// <param name="isNcMode">true=常亮模式, false=触发模式</param>
        void SetTriggerMode(bool isNcMode);

        /// <summary>
        /// 获取触发模式
        /// </summary>
        bool GetTriggerMode();

        /// <summary>
        /// 触发模式变化事件
        /// </summary>
        event Action<bool>? OnTriggerModeChanged;
    }

    /// <summary>
    /// 支持多通道的光源接口
    /// </summary>
    public interface IMultiChannelLight : ILightControl
    {
        /// <summary>
        /// 通道数量
        /// </summary>
        int ChannelCount { get; }

        /// <summary>
        /// 设置指定通道亮度
        /// </summary>
        void SetChannelIntensity(int channel, int intensity);

        /// <summary>
        /// 获取指定通道亮度
        /// </summary>
        int GetChannelIntensity(int channel);

        /// <summary>
        /// 设置指定通道开关
        /// </summary>
        void SetChannelSwitch(int channel, bool isOn);
    }
}