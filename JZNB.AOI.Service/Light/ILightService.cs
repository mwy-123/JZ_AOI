using JZNB.AOI.Common;
using JZNB.AOI.Globals.Light;
using JZNB.AOI.Model.Light;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.Light
{
    /// <summary>
    /// 光源服务接口
    /// </summary>
    public interface ILightService : IDisposable
    {
        #region 光源管理

        /// <summary>
        /// 注册光源
        /// </summary>
        /// <param name="lightTable">光源对象</param>
        /// <returns>是否成功</returns>
        bool RegisterLight(ILightControl lightControl);

        /// <summary>
        /// 注销光源
        /// </summary>
        /// <param name="lightType">光源类型</param>
        /// <returns>是否成功</returns>
        bool UnregisterLight(CameraType cameraType);

        /// <summary>
        /// 获取指定类型的光源对象
        /// </summary>
        /// <param name="lightType">光源类型</param>
        /// <returns>光源对象，不存在返回null</returns>
        ILightControl? GetLight(CameraType cameraType);

        /// <summary>
        /// 检查光源是否支持触发模式
        /// </summary>
        ITriggerModeLight? GetTriggerModeLight(CameraType cameraType);

        /// <summary>
        /// 获取指定类型的触发模式光源（如果支持）
        /// </summary>
        bool SupportsTriggerMode(CameraType cameraType);

        /// <summary>
        /// 获取所有光源对象
        /// </summary>
        /// <returns>光源对象列表</returns>
        List<ILightControl> GetAllLights();

        /// <summary>
        /// 获取所有已启用的光源
        /// </summary>
        /// <returns>已启用的光源列表</returns>
        List<ILightControl> GetEnabledLights();

        /// <summary>
        /// 获取所有已连接的光源
        /// </summary>
        /// <returns>已连接的光源列表</returns>
        List<ILightControl> GetConnectedLights();

        /// <summary>
        /// 获取所有支持触发模式的光源
        /// </summary>
        List<ITriggerModeLight> GetTriggerModeLights();

        /// <summary>
        /// 检查光源是否存在
        /// </summary>
        /// <param name="lightType">光源类型</param>
        /// <returns>是否存在</returns>
        bool HasLight(CameraType cameraType);

        /// <summary>
        /// 获取光源数量
        /// </summary>
        int LightCount { get; }

        #endregion

        #region 连接管理

        /// <summary>
        /// 连接指定光源
        /// </summary>
        /// <param name="lightType">光源类型</param>
        /// <returns>是否成功</returns>
        bool Connect(CameraType cameraType);

        /// <summary>
        /// 断开指定光源
        /// </summary>
        /// <param name="lightType">光源类型</param>
        /// <returns>是否成功</returns>
        bool Disconnect(CameraType cameraType);

        /// <summary>
        /// 连接所有已启用的光源
        /// </summary>
        void ConnectAll();

        /// <summary>
        /// 异步连接所有已启用的光源
        /// </summary>
        Task ConnectAllAsync();

        /// <summary>
        /// 断开所有光源
        /// </summary>
        void DisconnectAll();

        /// <summary>
        /// 获取光源连接状态
        /// </summary>
        /// <param name="lightType">光源类型</param>
        /// <returns>是否已连接</returns>
        bool IsConnected(CameraType cameraType);

        /// <summary>
        /// 获取所有光源连接状态
        /// </summary>
        /// <returns>光源类型与连接状态的字典</returns>
        Dictionary<CameraType, bool> GetAllConnectionStatus();

        /// <summary>
        /// 重连指定光源
        /// </summary>
        /// <param name="lightType">光源类型</param>
        /// <returns>是否成功</returns>
        bool Reconnect(CameraType cameraType);

        /// <summary>
        /// 重连所有断开的光源
        /// </summary>
        void ReconnectAll();

        #endregion

        #region 亮度控制

        /// <summary>
        /// 设置指定光源亮度
        /// </summary>
        /// <param name="lightType">光源类型</param>
        /// <param name="intensity">亮度值 (0-255)</param>
        void SetIntensity(CameraType cameraType, int intensity);

        /// <summary>
        /// 获取指定光源亮度（异步回调）
        /// </summary>
        /// <param name="lightType">光源类型</param>
        void GetIntensity(CameraType cameraType);

        /// <summary>
        /// 设置所有光源亮度
        /// </summary>
        /// <param name="intensity">亮度值</param>
        void SetAllIntensity(int intensity);

        /// <summary>
        /// 批量设置光源亮度
        /// </summary>
        /// <param name="intensityMap">光源类型与亮度值的字典</param>
        void SetBatchIntensity(Dictionary<CameraType, int> intensityMap);

        #endregion

        #region 开关控制

        /// <summary>
        /// 设置光源开关
        /// </summary>
        /// <param name="lightType">光源类型</param>
        /// <param name="isOn">是否打开</param>
        void SetSwitch(CameraType cameraType, bool isOn);

        /// <summary>
        /// 打开指定光源
        /// </summary>
        /// <param name="lightType">光源类型</param>
        void TurnOn(CameraType cameraType);

        /// <summary>
        /// 关闭指定光源
        /// </summary>
        /// <param name="lightType">光源类型</param>
        void TurnOff(CameraType cameraType);

        /// <summary>
        /// 打开所有已启用的光源
        /// </summary>
        void TurnOnAll();

        /// <summary>
        /// 关闭所有光源
        /// </summary>
        void TurnOffAll();

        /// <summary>
        /// 获取光源开关状态（异步回调）
        /// </summary>
        /// <param name="lightType">光源类型</param>
        void GetSwitchStatus(CameraType cameraType);

        /// <summary>
        /// 切换光源开关状态
        /// </summary>
        /// <param name="lightType">光源类型</param>
        void ToggleSwitch(CameraType cameraType);

        #endregion

        #region 触发模式控制

        /// <summary>
        /// 设置触发模式
        /// </summary>
        /// <param name="lightType">光源类型</param>
        /// <param name="isNcMode">true=常亮模式(NC), false=触发模式</param>
        bool SetTriggerMode(CameraType cameraType, bool isNcMode);

        /// <summary>
        /// 获取触发模式（异步回调）
        /// </summary>
        /// <param name="lightType">光源类型</param>
        void GetTriggerMode(CameraType cameraType);

        /// <summary>
        /// 设置所有光源触发模式
        /// </summary>
        /// <param name="isNcMode">是否常亮模式</param>
        void SetAllTriggerMode(bool isNcMode);

        /// <summary>
        /// 设置为常亮模式
        /// </summary>
        /// <param name="lightType">光源类型</param>
        void SetNormallyOnMode(CameraType cameraType);

        /// <summary>
        /// 设置为触发模式
        /// </summary>
        /// <param name="lightType">光源类型</param>
        void SetTriggerOnlyMode(CameraType cameraType);

        #endregion

        #region 复合操作

        /// <summary>
        /// 快速设置光源（亮度+开关）
        /// </summary>
        /// <param name="lightType">光源类型</param>
        /// <param name="intensity">亮度值</param>
        /// <param name="turnOn">是否开启</param>
        void QuickSetup(CameraType cameraType, int intensity, bool turnOn = true);

        /// <summary>
        /// 应用光源配置（从LightControlInfo）
        /// </summary>
        /// <param name="lightType">光源类型</param>
        /// <param name="controlInfo">控制信息</param>
        void ApplyControlInfo(CameraType cameraType, LightControlInfo controlInfo);

        /// <summary>
        /// 获取所有光源状态（异步回调）
        /// </summary>
        void GetAllLightStatus();

        #endregion

        #region 配置管理

        /// <summary>
        /// 获取光源配置信息
        /// </summary>
        /// <param name="lightType">光源类型</param>
        /// <returns>光源配置信息</returns>
        LightInfo? GetLightInfo(CameraType cameraType);

        /// <summary>
        /// 获取所有光源配置信息
        /// </summary>
        /// <returns>配置信息列表</returns>
        List<LightInfo> GetAllLightInfo();

        /// <summary>
        /// 更新光源配置到数据库
        /// </summary>
        /// <param name="lightInfo">光源配置信息</param>
        /// <returns>是否成功</returns>
        bool UpdateLightInfo(LightInfo lightInfo);

        /// <summary>
        /// 从数据库重新加载光源配置
        /// </summary>
        /// <param name="lightType">光源类型</param>
        /// <returns>是否成功</returns>
        bool ReloadLightConfig(CameraType cameraType);

        /// <summary>
        /// 从数据库重新加载所有光源配置
        /// </summary>
        void ReloadAllLightConfig();

        /// <summary>
        /// 保存光源控制状态到数据库
        /// </summary>
        /// <param name="lightType">光源类型</param>
        /// <param name="controlInfo">控制状态信息</param>
        /// <returns>是否成功</returns>
        bool SaveControlInfo(CameraType cameraType, LightControlInfo controlInfo);

        #endregion

        #region 事件

        /// <summary>
        /// 光源状态变化事件
        /// </summary>
        event Action<CameraType, LightControlInfo>? OnLightStatusChanged;

        /// <summary>
        /// 光源连接状态变化事件
        /// </summary>
        event Action<CameraType, bool>? OnConnectionStatusChanged;

        /// <summary>
        /// 光源注册事件
        /// </summary>
        event Action<CameraType, ILightControl>? OnLightRegistered;

        /// <summary>
        /// 光源注销事件
        /// </summary>
        event Action<CameraType>? OnLightUnregistered;

        /// <summary>
        /// 光源操作错误事件
        /// </summary>
        event Action<CameraType, string>? OnLightError;

        #endregion

        #region 状态查询

        /// <summary>
        /// 获取光源摘要信息
        /// </summary>
        /// <param name="lightType">光源类型</param>
        /// <returns>摘要信息字符串</returns>
        string GetLightSummary(CameraType lightType);

        /// <summary>
        /// 获取所有光源摘要信息
        /// </summary>
        /// <returns>摘要信息字典</returns>
        Dictionary<CameraType, string> GetAllLightSummary();

        /// <summary>
        /// 获取缓存的光源状态
        /// </summary>
        LightControlInfo? GetCachedStatus(CameraType cameraType);
        #endregion
    }
}