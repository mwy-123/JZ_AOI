using JZNB.AOI.Common;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Globals.Light;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Light;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.DbService;
using Microsoft.Extensions.DependencyInjection;
using PHAI.SEMI.AOI.DAL;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.Light
{
    /// <summary>
    /// 光源服务实现类
    /// 提供光源的注册、连接、控制、配置管理等完整功能
    /// </summary>
    public class LightService : ILightService
    {
        #region 常量

        private const string MODULE_NAME = "LightService";
        private const int COMMAND_INTERVAL_MS = 100;

        #endregion

        #region 私有字段

        /// <summary>
        /// 所有已注册的光源（线程安全）
        /// </summary>
        private readonly ConcurrentDictionary<CameraType, LightTable> _lights = new();

        /// <summary>
        /// 光源状态缓存
        /// </summary>
        private readonly ConcurrentDictionary<CameraType, LightControlInfo> _statusCache = new();

        /// <summary>
        /// 操作锁（按光源类型）
        /// </summary>
        private readonly ConcurrentDictionary<CameraType, SemaphoreSlim> _operationLocks = new();

        /// <summary>
        /// 资源释放标志
        /// </summary>
        private bool _disposed = false;

        /// <summary>
        /// 初始化完成标志
        /// </summary>
        private bool _initialized = false;

        #endregion

        #region 事件

        /// <summary>
        /// 光源状态变化事件
        /// </summary>
        public event Action<CameraType, LightControlInfo>? OnLightStatusChanged;

        /// <summary>
        /// 光源连接状态变化事件
        /// </summary>
        public event Action<CameraType, bool>? OnConnectionStatusChanged;

        /// <summary>
        /// 光源注册事件
        /// </summary>
        public event Action<CameraType, LightTable>? OnLightRegistered;

        /// <summary>
        /// 光源注销事件
        /// </summary>
        public event Action<CameraType>? OnLightUnregistered;

        /// <summary>
        /// 光源操作错误事件
        /// </summary>
        public event Action<CameraType, string>? OnLightError;

        #endregion

        #region 属性

        /// <summary>
        /// 获取光源数量
        /// </summary>
        public int LightCount => _lights.Count;

        #endregion

        #region 构造函数

        /// <summary>
        /// 构造函数 - 自动初始化光源
        /// </summary>
        public LightService()
        {
            InitializeLights();
        }

        /// <summary>
        /// 初始化光源
        /// 从相机服务获取关联的光源配置并注册
        /// </summary>
        private void InitializeLights()
        {
            try
            {
                LogService.Instance.Info("开始初始化光源服务...", MODULE_NAME);

                var config = BaseDBService<LightInfo>.Instance?.Context
                    .Queryable<LightInfo>()
                    .ToList();
                int registeredCount = 0;
                foreach (var con in config)
                {
                    try
                    {
                        if (con != null)
                        {
                            // 避免重复注册相同类型的光源
                            if (!HasLight(con.CameraType))
                            {
                                LightTable lightTable = new LightTable(con);
                                if (RegisterLight(lightTable))
                                {
                                    registeredCount++;
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        LogService.Instance.Error($"关联光源失败", MODULE_NAME);
                    }
                }

                _initialized = true;
                LogService.Instance.Info($"光源服务初始化完成，共注册 {registeredCount} 个光源", MODULE_NAME);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"光源服务初始化失败: {ex}", MODULE_NAME);
                _initialized = true; // 标记为已初始化，避免阻塞其他操作
            }
        }

        #endregion

        #region 光源管理

        /// <summary>
        /// 注册光源
        /// </summary>
        public bool RegisterLight(LightTable lightTable)
        {
            try
            {
                if (lightTable == null)
                {
                    LogService.Instance.Error("注册光源失败：光源对象为空", MODULE_NAME);
                    return false;
                }

                if (lightTable.LightInfo == null)
                {
                    LogService.Instance.Error("注册光源失败：光源配置信息为空", MODULE_NAME);
                    return false;
                }

                var lightType = lightTable.LightInfo.CameraType;

                // 创建操作锁
                _operationLocks.TryAdd(lightType, new SemaphoreSlim(1, 1));

                // 订阅光源状态回调
                lightTable.HandleLightStatus = (status) =>
                {
                    // 更新缓存
                    _statusCache[lightType] = status;
                    // 触发事件
                    OnLightStatusChanged?.Invoke(lightType, status);
                    LogService.Instance.Debug($"光源 {lightType} 状态更新: Intensity={status.Intensity}, IsOn={status.IsOn}, IsNcMode={status.IsInNcMode}", MODULE_NAME);
                };

                // 订阅连接事件
                lightTable.OnConnected = () =>
                {
                    OnConnectionStatusChanged?.Invoke(lightType, true);
                    LogService.Instance.Info($"光源 {lightType} 已连接", MODULE_NAME);
                };

                lightTable.OnDisconnected = () =>
                {
                    OnConnectionStatusChanged?.Invoke(lightType, false);
                    LogService.Instance.Warn($"光源 {lightType} 已断开", MODULE_NAME);
                };

                // 注册或更新
                if (_lights.TryAdd(lightType, lightTable))
                {
                    LogService.Instance.Info($"注册光源成功: {lightType} ({lightTable.GetConnectionInfo()})", MODULE_NAME);
                    OnLightRegistered?.Invoke(lightType, lightTable);
                    return true;
                }
                else
                {
                    // 已存在，先释放旧的再更新
                    if (_lights.TryGetValue(lightType, out var oldLight))
                    {
                        oldLight?.Dispose();
                    }
                    _lights[lightType] = lightTable;
                    LogService.Instance.Info($"更新光源: {lightType} ({lightTable.GetConnectionInfo()})", MODULE_NAME);
                    OnLightRegistered?.Invoke(lightType, lightTable);
                    return true;
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"注册光源异常: {ex}", MODULE_NAME);
                return false;
            }
        }

        /// <summary>
        /// 注销光源
        /// </summary>
        public bool UnregisterLight(CameraType cameraType)
        {
            try
            {
                if (_lights.TryRemove(cameraType, out var lightTable))
                {
                    lightTable?.Dispose();
                    _statusCache.TryRemove(cameraType, out _);
                    _operationLocks.TryRemove(cameraType, out var semaphore);
                    semaphore?.Dispose();

                    LogService.Instance.Info($"注销光源成功: {cameraType}", MODULE_NAME);
                    OnLightUnregistered?.Invoke(cameraType);
                    return true;
                }

                LogService.Instance.Warn($"注销光源失败，光源不存在: {cameraType}", MODULE_NAME);
                return false;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"注销光源异常: {ex}", MODULE_NAME);
                return false;
            }
        }

        /// <summary>
        /// 获取指定类型的光源对象
        /// </summary>
        public LightTable? GetLight(CameraType cameraType)
        {
            _lights.TryGetValue(cameraType, out var lightTable);
            return lightTable;
        }

        /// <summary>
        /// 获取所有光源对象
        /// </summary>
        public List<LightTable> GetAllLights()
        {
            return _lights.Values.ToList();
        }

        /// <summary>
        /// 获取所有已启用的光源
        /// </summary>
        public List<LightTable> GetEnabledLights()
        {
            return _lights.Values.Where(l => l.LightInfo?.Enable == true).ToList();
        }

        /// <summary>
        /// 获取所有已连接的光源
        /// </summary>
        public List<LightTable> GetConnectedLights()
        {
            return _lights.Values.Where(l => l.IsConnected).ToList();
        }

        /// <summary>
        /// 检查光源是否存在
        /// </summary>
        public bool HasLight(CameraType cameraType)
        {
            return _lights.ContainsKey(cameraType);
        }

        #endregion

        #region 连接管理

        /// <summary>
        /// 连接指定光源
        /// </summary>
        public bool Connect(CameraType cameraType)
        {
            try
            {
                var light = GetLight(cameraType);
                if (light == null)
                {
                    LogService.Instance.Error($"连接光源失败，光源不存在: {cameraType}", MODULE_NAME);
                    OnLightError?.Invoke(cameraType, "光源不存在");
                    return false;
                }

                if (!light.LightInfo.Enable)
                {
                    LogService.Instance.Warn($"光源未启用，跳过连接: {cameraType}", MODULE_NAME);
                    return false;
                }

                if (light.IsConnected)
                {
                    LogService.Instance.Info($"光源已连接，无需重复连接: {cameraType}", MODULE_NAME);
                    return true;
                }

                LogService.Instance.Info($"正在连接光源: {cameraType} ({light.GetConnectionInfo()})", MODULE_NAME);
                light.Connect();
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"连接光源异常: {cameraType} - {ex}", MODULE_NAME);
                OnLightError?.Invoke(cameraType, $"连接异常: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 断开指定光源
        /// </summary>
        public bool Disconnect(CameraType cameraType)
        {
            try
            {
                var light = GetLight(cameraType);
                if (light == null)
                {
                    LogService.Instance.Warn($"断开光源失败，光源不存在: {cameraType}", MODULE_NAME);
                    return false;
                }

                if (!light.IsConnected)
                {
                    LogService.Instance.Info($"光源未连接，无需断开: {cameraType}", MODULE_NAME);
                    return true;
                }

                LogService.Instance.Info($"正在断开光源: {cameraType}", MODULE_NAME);
                light.Disconnect();
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"断开光源异常: {cameraType} - {ex}", MODULE_NAME);
                OnLightError?.Invoke(cameraType, $"断开异常: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 连接所有已启用的光源
        /// </summary>
        public void ConnectAll()
        {
            var enabledLights = GetEnabledLights();
            LogService.Instance.Info($"开始连接所有光源，共 {enabledLights.Count} 个", MODULE_NAME);

            foreach (var light in enabledLights)
            {
                try
                {
                    Connect(light.LightInfo.CameraType);
                    Thread.Sleep(COMMAND_INTERVAL_MS); // 间隔执行，避免同时操作
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"连接光源 {light.LightInfo.CameraType} 失败: {ex.Message}", MODULE_NAME);
                }
            }
        }

        /// <summary>
        /// 异步连接所有已启用的光源
        /// </summary>
        public async Task ConnectAllAsync()
        {
            var enabledLights = GetEnabledLights();
            LogService.Instance.Info($"开始异步连接所有光源，共 {enabledLights.Count} 个", MODULE_NAME);

            var tasks = enabledLights.Select(async light =>
            {
                await Task.Run(() => Connect(light.LightInfo.CameraType));
                await Task.Delay(COMMAND_INTERVAL_MS);
            });

            await Task.WhenAll(tasks);
        }

        /// <summary>
        /// 断开所有光源
        /// </summary>
        public void DisconnectAll()
        {
            LogService.Instance.Info($"开始断开所有光源，共 {_lights.Count} 个", MODULE_NAME);

            foreach (var light in _lights.Values)
            {
                try
                {
                    light.Disconnect();
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"断开光源 {light.LightInfo.CameraType} 失败: {ex.Message}", MODULE_NAME);
                }
            }
        }

        /// <summary>
        /// 获取光源连接状态
        /// </summary>
        public bool IsConnected(CameraType cameraType)
        {
            var light = GetLight(cameraType);
            return light?.IsConnected ?? false;
        }

        /// <summary>
        /// 获取所有光源连接状态
        /// </summary>
        public Dictionary<CameraType, bool> GetAllConnectionStatus()
        {
            return _lights.ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value.IsConnected
            );
        }

        /// <summary>
        /// 重连指定光源
        /// </summary>
        public bool Reconnect(CameraType cameraType)
        {
            try
            {
                LogService.Instance.Info($"正在重连光源: {cameraType}", MODULE_NAME);
                Disconnect(cameraType);
                Thread.Sleep(500); // 等待完全断开
                return Connect(cameraType);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"重连光源异常: {cameraType} - {ex}", MODULE_NAME);
                return false;
            }
        }

        /// <summary>
        /// 重连所有断开的光源
        /// </summary>
        public void ReconnectAll()
        {
            var disconnectedLights = GetEnabledLights().Where(l => !l.IsConnected).ToList();
            LogService.Instance.Info($"开始重连断开的光源，共 {disconnectedLights.Count} 个", MODULE_NAME);

            foreach (var light in disconnectedLights)
            {
                Reconnect(light.LightInfo.CameraType);
            }
        }

        #endregion

        #region 亮度控制

        /// <summary>
        /// 设置指定光源亮度
        /// </summary>
        public void SetIntensity(CameraType cameraType, int intensity)
        {
            try
            {
                // 限制亮度范围
                intensity = Math.Clamp(intensity, 0, 255);

                var light = GetLight(cameraType);
                if (light == null)
                {
                    LogService.Instance.Error($"设置亮度失败，光源不存在: {cameraType}", MODULE_NAME);
                    OnLightError?.Invoke(cameraType, "光源不存在");
                    return;
                }

                if (!light.IsConnected)
                {
                    LogService.Instance.Warn($"设置亮度失败，光源未连接: {cameraType}", MODULE_NAME);
                    OnLightError?.Invoke(cameraType, "光源未连接");
                    return;
                }

                LogService.Instance.Info($"设置光源 {cameraType} 亮度: {intensity}", MODULE_NAME);
                light.SetRedLightIntensity(intensity);

                // 更新缓存
                if (_statusCache.TryGetValue(cameraType, out var status))
                {
                    status.Intensity = intensity;
                    _statusCache[cameraType] = status;
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"设置亮度异常: {cameraType} - {ex}", MODULE_NAME);
                OnLightError?.Invoke(cameraType, $"设置亮度异常: {ex.Message}");
            }
        }

        /// <summary>
        /// 获取指定光源亮度
        /// </summary>
        public void GetIntensity(CameraType cameraType)
        {
            try
            {
                var light = GetLight(cameraType);
                if (light == null)
                {
                    LogService.Instance.Error($"获取亮度失败，光源不存在: {cameraType}", MODULE_NAME);
                    return;
                }

                if (!light.IsConnected)
                {
                    LogService.Instance.Warn($"获取亮度失败，光源未连接: {cameraType}", MODULE_NAME);
                    return;
                }

                light.GetRedLightIntensity();
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"获取亮度异常: {cameraType} - {ex}", MODULE_NAME);
            }
        }

        /// <summary>
        /// 设置所有光源亮度
        /// </summary>
        public void SetAllIntensity(int intensity)
        {
            intensity = Math.Clamp(intensity, 0, 255);
            LogService.Instance.Info($"设置所有光源亮度: {intensity}", MODULE_NAME);

            foreach (var light in GetConnectedLights())
            {
                try
                {
                    SetIntensity(light.LightInfo.CameraType, intensity);
                    Thread.Sleep(COMMAND_INTERVAL_MS);
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"设置光源 {light.LightInfo.CameraType} 亮度失败: {ex.Message}", MODULE_NAME);
                }
            }
        }

        /// <summary>
        /// 批量设置光源亮度
        /// </summary>
        public void SetBatchIntensity(Dictionary<CameraType, int> intensityMap)
        {
            if (intensityMap == null || intensityMap.Count == 0)
            {
                return;
            }

            LogService.Instance.Info($"批量设置 {intensityMap.Count} 个光源亮度", MODULE_NAME);

            foreach (var kvp in intensityMap)
            {
                SetIntensity(kvp.Key, kvp.Value);
                Thread.Sleep(COMMAND_INTERVAL_MS);
            }
        }

        #endregion

        #region 开关控制

        /// <summary>
        /// 设置光源开关
        /// </summary>
        public void SetSwitch(CameraType cameraType, bool isOn)
        {
            try
            {
                var light = GetLight(cameraType);
                if (light == null)
                {
                    LogService.Instance.Error($"设置开关失败，光源不存在: {cameraType}", MODULE_NAME);
                    OnLightError?.Invoke(cameraType, "光源不存在");
                    return;
                }

                if (!light.IsConnected)
                {
                    LogService.Instance.Warn($"设置开关失败，光源未连接: {cameraType}", MODULE_NAME);
                    OnLightError?.Invoke(cameraType, "光源未连接");
                    return;
                }

                LogService.Instance.Info($"设置光源 {cameraType} 开关: {(isOn ? "开" : "关")}", MODULE_NAME);
                light.SetRedLightSwitch(isOn);

                // 更新缓存
                if (_statusCache.TryGetValue(cameraType, out var status))
                {
                    status.IsOn = isOn;
                    _statusCache[cameraType] = status;
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"设置开关异常: {cameraType} - {ex}", MODULE_NAME);
                OnLightError?.Invoke(cameraType, $"设置开关异常: {ex.Message}");
            }
        }

        /// <summary>
        /// 打开指定光源
        /// </summary>
        public void TurnOn(CameraType cameraType)
        {
            SetSwitch(cameraType, true);
        }

        /// <summary>
        /// 关闭指定光源
        /// </summary>
        public void TurnOff(CameraType cameraType)
        {
            SetSwitch(cameraType, false);
        }

        /// <summary>
        /// 打开所有已启用的光源
        /// </summary>
        public void TurnOnAll()
        {
            LogService.Instance.Info("打开所有光源", MODULE_NAME);

            foreach (var light in GetConnectedLights())
            {
                try
                {
                    TurnOn(light.LightInfo.CameraType);
                    Thread.Sleep(COMMAND_INTERVAL_MS);
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"打开光源 {light.LightInfo.CameraType} 失败: {ex.Message}", MODULE_NAME);
                }
            }
        }

        /// <summary>
        /// 关闭所有光源
        /// </summary>
        public void TurnOffAll()
        {
            LogService.Instance.Info("关闭所有光源", MODULE_NAME);

            foreach (var light in GetConnectedLights())
            {
                try
                {
                    TurnOff(light.LightInfo.CameraType);
                    Thread.Sleep(COMMAND_INTERVAL_MS);
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"关闭光源 {light.LightInfo.CameraType} 失败: {ex.Message}", MODULE_NAME);
                }
            }
        }

        /// <summary>
        /// 获取光源开关状态
        /// </summary>
        public void GetSwitchStatus(CameraType cameraType)
        {
            try
            {
                var light = GetLight(cameraType);
                if (light == null)
                {
                    LogService.Instance.Error($"获取开关状态失败，光源不存在: {cameraType}", MODULE_NAME);
                    return;
                }

                if (!light.IsConnected)
                {
                    LogService.Instance.Warn($"获取开关状态失败，光源未连接: {cameraType}", MODULE_NAME);
                    return;
                }

                light.GetRedLightSwitch();
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"获取开关状态异常: {cameraType} - {ex}", MODULE_NAME);
            }
        }

        /// <summary>
        /// 切换光源开关状态
        /// </summary>
        public void ToggleSwitch(CameraType cameraType)
        {
            if (_statusCache.TryGetValue(cameraType, out var status))
            {
                SetSwitch(cameraType, !status.IsOn);
            }
            else
            {
                // 如果没有缓存，先获取状态再切换
                LogService.Instance.Warn($"光源 {cameraType} 状态未知，无法切换", MODULE_NAME);
            }
        }

        #endregion

        #region 触发模式控制

        /// <summary>
        /// 设置触发模式
        /// </summary>
        public void SetTriggerMode(CameraType cameraType, bool isNcMode)
        {
            try
            {
                var light = GetLight(cameraType);
                if (light == null)
                {
                    LogService.Instance.Error($"设置触发模式失败，光源不存在: {cameraType}", MODULE_NAME);
                    OnLightError?.Invoke(cameraType, "光源不存在");
                    return;
                }

                if (!light.IsConnected)
                {
                    LogService.Instance.Warn($"设置触发模式失败，光源未连接: {cameraType}", MODULE_NAME);
                    OnLightError?.Invoke(cameraType, "光源未连接");
                    return;
                }

                LogService.Instance.Info($"设置光源 {cameraType} 触发模式: {(isNcMode ? "常亮" : "触发")}", MODULE_NAME);
                light.SetRedLightTriggerMode(isNcMode);

                // 更新缓存
                if (_statusCache.TryGetValue(cameraType, out var status))
                {
                    status.IsInNcMode = isNcMode;
                    _statusCache[cameraType] = status;
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"设置触发模式异常: {cameraType} - {ex}", MODULE_NAME);
                OnLightError?.Invoke(cameraType, $"设置触发模式异常: {ex.Message}");
            }
        }

        /// <summary>
        /// 获取触发模式
        /// </summary>
        public void GetTriggerMode(CameraType cameraType)
        {
            try
            {
                var light = GetLight(cameraType);
                if (light == null)
                {
                    LogService.Instance.Error($"获取触发模式失败，光源不存在: {cameraType}", MODULE_NAME);
                    return;
                }

                if (!light.IsConnected)
                {
                    LogService.Instance.Warn($"获取触发模式失败，光源未连接: {cameraType}", MODULE_NAME);
                    return;
                }

                light.GetRedLightTriggerMode();
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"获取触发模式异常: {cameraType} - {ex}", MODULE_NAME);
            }
        }

        /// <summary>
        /// 设置所有光源触发模式
        /// </summary>
        public void SetAllTriggerMode(bool isNcMode)
        {
            LogService.Instance.Info($"设置所有光源触发模式: {(isNcMode ? "常亮" : "触发")}", MODULE_NAME);

            foreach (var light in GetConnectedLights())
            {
                try
                {
                    SetTriggerMode(light.LightInfo.CameraType, isNcMode);
                    Thread.Sleep(COMMAND_INTERVAL_MS);
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"设置光源 {light.LightInfo.CameraType} 触发模式失败: {ex.Message}", MODULE_NAME);
                }
            }
        }

        /// <summary>
        /// 设置为常亮模式
        /// </summary>
        public void SetNormallyOnMode(CameraType cameraType)
        {
            SetTriggerMode(cameraType, true);
        }

        /// <summary>
        /// 设置为触发模式
        /// </summary>
        public void SetTriggerOnlyMode(CameraType cameraType)
        {
            SetTriggerMode(cameraType, false);
        }

        #endregion

        #region 复合操作

        /// <summary>
        /// 快速设置光源（亮度+开关）
        /// </summary>
        public void QuickSetup(CameraType cameraType, int intensity, bool turnOn = true)
        {
            try
            {
                LogService.Instance.Info($"快速设置光源 {cameraType}: 亮度={intensity}, 开启={turnOn}", MODULE_NAME);

                SetIntensity(cameraType, intensity);
                Thread.Sleep(COMMAND_INTERVAL_MS);
                SetSwitch(cameraType, turnOn);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"快速设置光源异常: {cameraType} - {ex}", MODULE_NAME);
            }
        }

        /// <summary>
        /// 应用光源配置
        /// </summary>
        public void ApplyControlInfo(CameraType cameraType, LightControlInfo controlInfo)
        {
            try
            {
                LogService.Instance.Info($"应用光源配置 {cameraType}: {controlInfo}", MODULE_NAME);

                SetIntensity(cameraType, controlInfo.Intensity);
                Thread.Sleep(COMMAND_INTERVAL_MS);
                SetTriggerMode(cameraType, controlInfo.IsInNcMode);
                Thread.Sleep(COMMAND_INTERVAL_MS);
                SetSwitch(cameraType, controlInfo.IsOn);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"应用光源配置异常: {cameraType} - {ex}", MODULE_NAME);
            }
        }

        /// <summary>
        /// 获取所有光源状态
        /// </summary>
        public void GetAllLightStatus()
        {
            LogService.Instance.Info("获取所有光源状态", MODULE_NAME);

            foreach (var light in GetConnectedLights())
            {
                try
                {
                    GetIntensity(light.LightInfo.CameraType);
                    Thread.Sleep(COMMAND_INTERVAL_MS);
                    GetSwitchStatus(light.LightInfo.CameraType);
                    Thread.Sleep(COMMAND_INTERVAL_MS);
                    GetTriggerMode(light.LightInfo.CameraType);
                    Thread.Sleep(COMMAND_INTERVAL_MS);
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"获取光源 {light.LightInfo.CameraType} 状态失败: {ex.Message}", MODULE_NAME);
                }
            }
        }

        #endregion

        #region 配置管理

        /// <summary>
        /// 获取光源配置信息
        /// </summary>
        public LightInfo? GetLightInfo(CameraType cameraType)
        {
            var light = GetLight(cameraType);
            return light?.LightInfo;
        }

        /// <summary>
        /// 获取所有光源配置信息
        /// </summary>
        public List<LightInfo> GetAllLightInfo()
        {
            return _lights.Values
                .Where(l => l.LightInfo != null)
                .Select(l => l.LightInfo)
                .ToList();
        }

        /// <summary>
        /// 更新光源配置到数据库
        /// </summary>
        public bool UpdateLightInfo(LightInfo lightInfo)
        {
            try
            {
                if (lightInfo == null)
                {
                    LogService.Instance.Error("更新配置失败：配置为空", MODULE_NAME);
                    return false;
                }

                // 更新数据库
                int result = BaseDBService<LightInfo>.Instance!.Context.Updateable(lightInfo).ExecuteCommand();
                if (result > 0)
                {
                    // 重新加载配置到内存
                    ReloadLightConfig(lightInfo.CameraType);
                    LogService.Instance.Info($"更新光源配置成功: {lightInfo.CameraType}", MODULE_NAME);
                    return true;
                }

                LogService.Instance.Error($"更新光源配置失败: {lightInfo.CameraType}", MODULE_NAME);
                return false;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"更新光源配置异常: {ex}", MODULE_NAME);
                return false;
            }
        }

        /// <summary>
        /// 从数据库重新加载光源配置
        /// </summary>
        public bool ReloadLightConfig(CameraType cameraType)
        {
            try
            {
                var lightInfo = BaseDBService<LightInfo>.Instance!.Context
                    .Queryable<LightInfo>()
                    .Where(l => l.CameraType == cameraType)
                    .First();

                if (lightInfo == null)
                {
                    LogService.Instance.Error($"重新加载配置失败，未找到配置: {cameraType}", MODULE_NAME);
                    return false;
                }

                var existingLight = GetLight(cameraType);
                if (existingLight != null)
                {
                    bool wasConnected = existingLight.IsConnected;

                    if (wasConnected)
                    {
                        existingLight.Disconnect();
                        Thread.Sleep(500);
                    }

                    existingLight.LightInfo = lightInfo;

                    if (wasConnected && lightInfo.Enable)
                    {
                        existingLight.Connect();
                    }
                }
                else
                {
                    // 如果不存在，创建新的光源对象
                    var newLight = new LightTable(lightInfo);
                    RegisterLight(newLight);
                }

                LogService.Instance.Info($"重新加载光源配置成功: {cameraType}", MODULE_NAME);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"重新加载光源配置异常: {ex}", MODULE_NAME);
                return false;
            }
        }

        /// <summary>
        /// 从数据库重新加载所有光源配置
        /// </summary>
        public void ReloadAllLightConfig()
        {
            LogService.Instance.Info("开始重新加载所有光源配置", MODULE_NAME);

            foreach (var lightType in _lights.Keys.ToList())
            {
                ReloadLightConfig(lightType);
            }
        }

        /// <summary>
        /// 保存光源控制状态到数据库
        /// </summary>
        public bool SaveControlInfo(CameraType cameraType, LightControlInfo controlInfo)  
        {
            //**************************待实现**************************
            return true;
        }

        #endregion

        #region 状态查询

        /// <summary>
        /// 获取光源摘要信息
        /// </summary>
        public string GetLightSummary(CameraType cameraType)
        {
            var light = GetLight(cameraType);
            if (light == null)
            {
                return $"{cameraType}: 未注册";
            }

            var info = light.LightInfo;
            var connected = light.IsConnected ? "已连接" : "未连接";
            var enabled = info.Enable ? "已启用" : "已禁用";

            string statusStr = "未知";
            if (_statusCache.TryGetValue(cameraType, out var status))
            {
                statusStr = $"亮度={status.Intensity}, 开关={(status.IsOn ? "开" : "关")}, 模式={(status.IsInNcMode ? "常亮" : "触发")}";
            }

            return $"{cameraType}: {enabled}, {connected}, {light.GetConnectionInfo()}, {statusStr}";
        }

        /// <summary>
        /// 获取所有光源摘要信息
        /// </summary>
        public Dictionary<CameraType, string> GetAllLightSummary()
        {
            return _lights.Keys.ToDictionary(
                lightType => lightType,
                lightType => GetLightSummary(lightType)
            );
        }

        #endregion

        #region IDisposable

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    LogService.Instance.Info("正在释放光源服务资源...", MODULE_NAME);

                    // 断开所有连接
                    DisconnectAll();

                    // 释放所有光源对象
                    foreach (var light in _lights.Values)
                    {
                        try
                        {
                            light?.Dispose();
                        }
                        catch { }
                    }

                    _lights.Clear();
                    _statusCache.Clear();

                    // 释放锁
                    foreach (var semaphore in _operationLocks.Values)
                    {
                        semaphore?.Dispose();
                    }
                    _operationLocks.Clear();

                    LogService.Instance.Info("光源服务资源释放完成", MODULE_NAME);
                }

                _disposed = true;
            }
        }

        /// <summary>
        /// 析构函数
        /// </summary>
        ~LightService()
        {
            Dispose(false);
        }

        #endregion
    }
}