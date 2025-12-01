using Dm.util;
using JZNB.AOI.Camera.Abstractions;
using JZNB.AOI.Camera.Cameras.FrameGrabber;
using JZNB.AOI.Camera.Events;
using JZNB.AOI.Camera.Factories;
using JZNB.AOI.Camera.Models;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace JZNB.AOI.Camera.Manager
{
    public class CameraManager
    {
        #region 单例

        private static readonly Lazy<CameraManager> _instance =
            new(() => new CameraManager(), LazyThreadSafetyMode.ExecutionAndPublication);

        /// <summary>
        /// 单例实例
        /// </summary>
        public static CameraManager Instance => _instance.Value;

        #endregion

        #region 私有字段
        /// <summary>
        /// 工厂字典
        /// </summary>
        private readonly ConcurrentDictionary<string, ICameraFactory> _factories = new();

        /// <summary>
        /// 所有已注册的相机
        /// </summary>
        private readonly ConcurrentDictionary<string, ICamera> _cameras = new();

        /// <summary>
        /// 可用设备列表（用于UI绑定）
        /// </summary>
        private readonly ObservableCollection<ICameraConfig> _availableDevices = new();
        private readonly object _lockObject = new();
        private bool _disposed;

        /// <summary>
        /// 设备枚举取消令牌源
        /// </summary>
        private CancellationTokenSource? _enumerateCts;

        #endregion

        #region 属性

        /// <summary>
        /// 所有已注册的相机
        /// </summary>
        public IReadOnlyDictionary<string, ICamera> Cameras => _cameras;

        /// <summary>
        /// 相机数量
        /// </summary>
        public int CameraCount => _cameras.Count;

        /// <summary>
        /// 可用设备列表（用于UI绑定）
        /// </summary>
        public ObservableCollection<ICameraConfig> AvailableDevices => _availableDevices;

        /// <summary>
        /// 已注册的工厂名称列表
        /// </summary>
        public IReadOnlyCollection<string> RegisteredFactories => _factories.Keys.ToList();

        /// <summary>
        /// 是否已初始化
        /// </summary>
        public bool IsInitialized => _factories.Count > 0;

        #endregion

        #region 事件

        /// <summary>
        /// 相机添加事件
        /// </summary>
        public event EventHandler<ICamera>? CameraAdded;

        /// <summary>
        /// 相机移除事件
        /// </summary>
        public event EventHandler<string>? CameraRemoved;

        /// <summary>
        /// 设备枚举完成事件
        /// </summary>
        public event EventHandler<IReadOnlyList<ICameraConfig>>? DevicesEnumerated;

        /// <summary>
        /// 全局帧到达事件（任意相机的帧）
        /// </summary>
        public event EventHandler<FrameGrabbedEventArgs>? GlobalFrameArrived;

        /// <summary>
        /// 全局错误事件
        /// </summary>
        public event EventHandler<CameraErrorEvents>? GlobalErrorOccurred;

        /// <summary>
        /// 相机状态变化事件
        /// </summary>
        public event EventHandler<CameraStatusChangedEventArgs>? CameraStatusChanged;

        #endregion

        #region 构造函数

        private CameraManager()
        {
            // 默认注册 Bopixel 工厂
            RegisterFactory("Bopixel", new BopixelCameraFactory());
            LogService.Instance.Info("[CameraManager] 相机管理器已初始化", "Camera");
        }

        #endregion

        #region 工厂管理

        /// <summary>
        /// 注册相机工厂
        /// </summary>
        /// <param name="name">工厂名称</param>
        /// <param name="factory">工厂实例</param>
        public void RegisterFactory(string name, ICameraFactory factory)
        {
            if (string.IsNullOrEmpty(name))
                throw new ArgumentNullException(nameof(name));
            if (factory == null)
                throw new ArgumentNullException(nameof(factory));

            _factories.AddOrUpdate(name, factory, (key, old) =>
            {
                // 如果旧工厂实现了IDisposable，释放它
                if (old is IDisposable disposable)
                {
                    disposable.Dispose();
                }
                return factory;
            });

            LogService.Instance.Info($"[CameraManager] 已注册工厂: {name}", "Camera");
        }

        /// <summary>
        /// 注销相机工厂
        /// </summary>
        /// <param name="name">工厂名称</param>
        public void UnregisterFactory(string name)
        {
            if (_factories.TryRemove(name, out var factory))
            {
                if (factory is IDisposable disposable)
                {
                    disposable.Dispose();
                }
                LogService.Instance.Info($"[CameraManager] 已注销工厂: {name}", "Camera");
            }
        }

        /// <summary>
        /// 获取指定名称的工厂
        /// </summary>
        /// <param name="name">工厂名称</param>
        /// <returns>工厂实例，不存在则返回null</returns>
        public ICameraFactory? GetFactory(string name)
        {
            _factories.TryGetValue(name, out var factory);
            return factory;
        }

        /// <summary>
        /// 获取指定类型的工厂
        /// </summary>
        public TFactory? GetFactory<TFactory>() where TFactory : class, ICameraFactory
        {
            return _factories.Values.OfType<TFactory>().FirstOrDefault();
        }

        /// <summary>
        /// 获取Bopixel工厂
        /// </summary>
        public BopixelCameraFactory? GetBopixelFactory()
        {
            return GetFactory("Bopixel") as BopixelCameraFactory;
        }

        /// <summary>
        /// 根据连接类型获取工厂
        /// </summary>
        public ICameraFactory? GetFactoryByConnectionType(ConnectionType connectionType)
        {
            return _factories.Values.FirstOrDefault(f => f.ConnectionType == connectionType);
        }

        #endregion

        #region 设备枚举

        /// <summary>
        /// 枚举所有可用设备
        /// </summary>
        /// <returns>可用设备列表</returns>
        public IReadOnlyList<ICameraConfig> EnumerateAllDevices()
        {
            var allDevices = new List<ICameraConfig>();

            lock (_lockObject)
            {
                _availableDevices.Clear();

                foreach (var kv in _factories)
                {
                    try
                    {
                        var devices = kv.Value.EnumerateDevices();
                        foreach (var device in devices)
                        {
                            allDevices.Add(device);
                            _availableDevices.Add(device);
                        }

                        LogService.Instance.Info($"[CameraManager] 工厂 {kv.Key} 枚举到 {devices.Count} 个设备", "Camera");
                    }
                    catch (Exception ex)
                    {
                        LogService.Instance.Error($"[CameraManager] 工厂 {kv.Key} 枚举设备失败: {ex.Message}", "Camera");
                    }
                }
            }

            DevicesEnumerated?.Invoke(this, allDevices);
            LogService.Instance.Info($"[CameraManager] 共枚举到 {allDevices.Count} 个设备", "Camera");
            return allDevices;
        }

        /// <summary>
        /// 异步枚举所有可用设备
        /// </summary>
        public async Task<IReadOnlyList<ICameraConfig>> EnumerateAllDevicesAsync(CancellationToken cancellationToken = default)
        {
            // 取消之前的枚举任务
            _enumerateCts?.Cancel();
            _enumerateCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

            return await Task.Run(() => EnumerateAllDevices(), _enumerateCts.Token);
        }

        /// <summary>
        /// 枚举指定类型的设备
        /// </summary>
        /// <param name="connectionType">连接类型</param>
        /// <returns>设备列表</returns>
        public IReadOnlyList<ICameraConfig> EnumerateDevices(ConnectionType connectionType)
        {
            var factory = GetFactoryByConnectionType(connectionType);
            if (factory == null)
            {
                LogService.Instance.Warn($"[CameraManager] 未找到连接类型 {connectionType} 的工厂", "Camera");
                return Array.Empty<ICameraConfig>();
            }

            try
            {
                return factory.EnumerateDevices();
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraManager] 枚举 {connectionType} 设备失败: {ex.Message}", "Camera");
                return Array.Empty<ICameraConfig>();
            }
        }

        /// <summary>
        /// 枚举指定工厂的设备
        /// </summary>
        /// <param name="factoryName">工厂名称</param>
        /// <returns>设备列表</returns>
        public IReadOnlyList<ICameraConfig> EnumerateDevices(string factoryName)
        {
            var factory = GetFactory(factoryName);
            if (factory == null)
            {
                LogService.Instance.Warn($"[CameraManager] 未找到工厂: {factoryName}", "Camera");
                return Array.Empty<ICameraConfig>();
            }

            try
            {
                return factory.EnumerateDevices();
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraManager] 枚举 {factoryName} 设备失败: {ex.Message}", "Camera");
                return Array.Empty<ICameraConfig>();
            }
        }

        #endregion

        #region 相机创建

        /// <summary>
        /// 根据设备配置创建相机
        /// </summary>
        /// <param name="config">设备配置</param>
        /// <returns>创建的相机实例</returns>
        public ICamera? CreateCamera(ICameraConfig config)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));

            // 检查是否已存在
            if (_cameras.ContainsKey(config.Name))
            {
                LogService.Instance.Warn($"[CameraManager] 相机 {config.Name} 已存在，返回现有实例", "Camera");
                return _cameras[config.Name];
            }

            // 根据连接类型查找工厂
            var factory = GetFactoryByConnectionType(config.ConnectionType);
            if (factory == null)
            {
                LogService.Instance.Error($"[CameraManager] 未找到连接类型 {config.ConnectionType} 的工厂", "Camera");
                return null;
            }

            try
            {
                var camera = factory.CreateCamera(config);
                RegisterCamera(camera);
                return camera;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraManager] 创建相机 {config.Name} 失败: {ex.Message}", "Camera");
                return null;
            }
        }

        /// <summary>
        /// 创建 Bopixel 相机
        /// </summary>
        /// <param name="cardIndex">采集卡索引</param>
        /// <param name="cameraIndex">相机索引</param>
        /// <param name="name">自定义名称（可选）</param>
        /// <returns>创建的 Bopixel 相机实例</returns>
        public BopixelCamera? CreateBopixelCamera(uint cardIndex, uint cameraIndex, string? name = null)
        {
            var id = name ?? $"Bopixel_Card{cardIndex}_Cam{cameraIndex}";

            // 检查是否已存在
            if (_cameras.TryGetValue(id, out var existing))
            {
                LogService.Instance.Warn($"[CameraManager] 相机 {id} 已存在，返回现有实例", "Camera");
                return existing as BopixelCamera;
            }

            var factory = GetBopixelFactory();
            if (factory == null)
            {
                LogService.Instance.Error("[CameraManager] Bopixel工厂未注册", "Camera");
                return null;
            }

            try
            {
                var camera = (BopixelCamera)factory.CreateCamera(cardIndex, cameraIndex);

                // 如果指定了自定义名称，更新配置
                if (!string.IsNullOrEmpty(name))
                {
                    camera.BopixelConfig.Name = name;
                }

                RegisterCamera(camera);
                return camera;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraManager] 创建Bopixel相机 Card{cardIndex}_Cam{cameraIndex} 失败: {ex.Message}", "Camera");
                return null;
            }
        }

        /// <summary>
        /// 批量创建指定采集卡上的所有相机
        /// </summary>
        /// <param name="cardIndex">采集卡索引</param>
        /// <param name="cameraCount">相机数量（默认4个）</param>
        /// <returns>创建的相机列表</returns>
        public List<BopixelCamera> CreateAllBopixelCamerasOnCard(uint cardIndex, uint cameraCount = 4)
        {
            var cameras = new List<BopixelCamera>();

            for (uint i = 0; i < cameraCount; i++)
            {
                var camera = CreateBopixelCamera(cardIndex, i);
                if (camera != null)
                {
                    cameras.Add(camera);
                }
            }

            LogService.Instance.Info($"[CameraManager] 在采集卡 {cardIndex} 上创建了 {cameras.Count} 个相机", "Camera");
            return cameras;
        }

        /// <summary>
        /// 批量创建多张采集卡上的相机
        /// </summary>
        /// <param name="cardCount">采集卡数量</param>
        /// <param name="camerasPerCard">每张卡的相机数量</param>
        /// <returns>创建的相机列表</returns>
        public List<BopixelCamera> CreateAllBopixelCameras(uint cardCount, uint camerasPerCard = 4)
        {
            var cameras = new List<BopixelCamera>();

            for (uint card = 0; card < cardCount; card++)
            {
                cameras.AddRange(CreateAllBopixelCamerasOnCard(card, camerasPerCard));
            }

            return cameras;
        }

        /// <summary>
        /// 注册相机到管理器
        /// </summary>
        /// <param name="camera">相机实例</param>
        private void RegisterCamera(ICamera camera)
        {
            if (camera == null)
                throw new ArgumentNullException(nameof(camera));

            if (_cameras.TryAdd(camera.Config.Name, camera))
            {
                // 订阅相机事件
                SubscribeCameraEvents(camera);

                CameraAdded?.Invoke(this, camera);
                LogService.Instance.Info($"[CameraManager] 已注册相机: {camera.Config.Name}", "Camera");
            }
            else
            {
                LogService.Instance.Warn($"[CameraManager] 相机 {camera.Config.Name} 注册失败，可能已存在", "Camera");
            }
        }

        /// <summary>
        /// 手动注册外部创建的相机
        /// </summary>
        /// <param name="camera">相机实例</param>
        public void RegisterExternalCamera(ICamera camera)
        {
            RegisterCamera(camera);
        }

        #endregion

        #region 相机获取

        /// <summary>
        /// 根据名称获取相机
        /// </summary>
        /// <param name="name">相机名称</param>
        /// <returns>相机实例，不存在则返回null</returns>
        public ICamera? GetCamera(string name)
        {
            _cameras.TryGetValue(name, out var camera);
            return camera;
        }

        /// <summary>
        /// 根据名称获取指定类型的相机
        /// </summary>
        /// <typeparam name="T">相机类型</typeparam>
        /// <param name="name">相机名称</param>
        /// <returns>相机实例，不存在或类型不匹配则返回null</returns>
        public T? GetCamera<T>(string name) where T : class, ICamera
        {
            return GetCamera(name) as T;
        }

        /// <summary>
        /// 获取 Bopixel 相机
        /// </summary>
        /// <param name="cardIndex">采集卡索引</param>
        /// <param name="cameraIndex">相机索引</param>
        /// <returns>Bopixel相机实例</returns>
        public BopixelCamera? GetBopixelCamera(uint cardIndex, uint cameraIndex)
        {
            var id = $"Bopixel_Card{cardIndex}_Cam{cameraIndex}";
            return GetCamera<BopixelCamera>(id);
        }

        /// <summary>
        /// 获取或创建 Bopixel 相机
        /// </summary>
        /// <param name="cardIndex">采集卡索引</param>
        /// <param name="cameraIndex">相机索引</param>
        /// <returns>Bopixel相机实例</returns>
        public BopixelCamera? GetOrCreateBopixelCamera(uint cardIndex, uint cameraIndex)
        {
            var camera = GetBopixelCamera(cardIndex, cameraIndex);
            if (camera == null)
            {
                camera = CreateBopixelCamera(cardIndex, cameraIndex);
            }
            return camera;
        }

        /// <summary>
        /// 获取所有相机
        /// </summary>
        /// <returns>所有相机列表</returns>
        public IReadOnlyList<ICamera> GetAllCameras()
        {
            return _cameras.Values.ToList();
        }

        /// <summary>
        /// 获取指定类型的所有相机
        /// </summary>
        /// <typeparam name="T">相机类型</typeparam>
        /// <returns>指定类型的相机列表</returns>
        public IReadOnlyList<T> GetCameras<T>() where T : class, ICamera
        {
            return _cameras.Values.OfType<T>().ToList();
        }

        /// <summary>
        /// 获取指定采集卡上的所有相机
        /// </summary>
        /// <param name="cardIndex">采集卡索引</param>
        /// <returns>该采集卡上的所有相机</returns>
        public IReadOnlyList<BopixelCamera> GetCamerasOnCard(uint cardIndex)
        {
            return _cameras.Values
                .OfType<BopixelCamera>()
                .Where(c => c.CardIndex == cardIndex)
                .OrderBy(c => c.CameraIndex)
                .ToList();
        }

        /// <summary>
        /// 检查相机是否存在
        /// </summary>
        /// <param name="name">相机名称</param>
        /// <returns>是否存在</returns>
        public bool ContainsCamera(string name)
        {
            return _cameras.ContainsKey(name);
        }

        /// <summary>
        /// 获取相机名称列表
        /// </summary>
        /// <returns>所有相机名称</returns>
        public IReadOnlyList<string> GetCameraNames()
        {
            return _cameras.Keys.ToList();
        }

        #endregion

        #region 相机移除

        /// <summary>
        /// 移除相机
        /// </summary>
        /// <param name="name">相机名称</param>
        /// <param name="dispose">是否释放资源</param>
        /// <returns>是否成功移除</returns>
        public bool RemoveCamera(string name, bool dispose = true)
        {
            if (_cameras.TryRemove(name, out var camera))
            {
                // 取消订阅事件
                UnsubscribeCameraEvents(camera);

                if (dispose)
                {
                    try
                    {
                        camera.Dispose();
                    }
                    catch (Exception ex)
                    {
                        LogService.Instance.Error($"[CameraManager] 释放相机 {name} 失败: {ex.Message}", "Camera");
                    }
                }

                CameraRemoved?.Invoke(this, name);
                LogService.Instance.Info($"[CameraManager] 已移除相机: {name}", "Camera");
                return true;
            }
            return false;
        }

        /// <summary>
        /// 移除所有相机
        /// </summary>
        /// <param name="dispose">是否释放资源</param>
        public void RemoveAllCameras(bool dispose = true)
        {
            foreach (var name in _cameras.Keys.ToList())
            {
                RemoveCamera(name, dispose);
            }
            LogService.Instance.Info("[CameraManager] 已移除所有相机", "Camera");
        }

        /// <summary>
        /// 移除指定采集卡上的所有相机
        /// </summary>
        /// <param name="cardIndex">采集卡索引</param>
        /// <param name="dispose">是否释放资源</param>
        public void RemoveCamerasOnCard(uint cardIndex, bool dispose = true)
        {
            var camerasToRemove = GetCamerasOnCard(cardIndex);
            foreach (var camera in camerasToRemove)
            {
                RemoveCamera(camera.Config.Name, dispose);
            }
        }

        #endregion

        #region 批量操作

        /// <summary>
        /// 连接所有相机
        /// </summary>
        /// <returns>成功连接的相机数量</returns>
        public int ConnectAll()
        {
            int successCount = 0;

            foreach (var camera in _cameras.Values)
            {
                try
                {
                    if (camera.Connect())
                    {
                        successCount++;
                    }
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"[CameraManager] 连接相机 {camera.Config.Name} 失败: {ex.Message}", "Camera");
                }
            }

            LogService.Instance.Info($"[CameraManager] 连接完成，成功 {successCount}/{_cameras.Count}", "Camera");
            return successCount;
        }

        /// <summary>
        /// 异步连接所有相机
        /// </summary>
        public async Task<int> ConnectAllAsync(CancellationToken cancellationToken = default)
        {
            var tasks = _cameras.Values.Select(camera => Task.Run(() =>
            {
                try
                {
                    return camera.Connect() ? 1 : 0;
                }
                catch
                {
                    return 0;
                }
            }, cancellationToken));

            var results = await Task.WhenAll(tasks);
            int successCount = results.Sum();

            LogService.Instance.Info($"[CameraManager] 异步连接完成，成功 {successCount}/{_cameras.Count}", "Camera");
            return successCount;
        }

        /// <summary>
        /// 断开所有相机
        /// </summary>
        /// <returns>成功断开的相机数量</returns>
        public int DisconnectAll()
        {
            int successCount = 0;

            foreach (var camera in _cameras.Values)
            {
                try
                {
                    if (camera.Disconnect())
                    {
                        successCount++;
                    }
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"[CameraManager] 断开相机 {camera.Config.Name} 失败: {ex.Message}", "Camera");
                }
            }

            LogService.Instance.Info($"[CameraManager] 断开完成，成功 {successCount}/{_cameras.Count}", "Camera");
            return successCount;
        }

        /// <summary>
        /// 开始所有相机采集
        /// </summary>
        /// <returns>成功开始的相机数量</returns>
        public int StartGrabbingAll()
        {
            int successCount = 0;

            foreach (var camera in _cameras.Values)
            {
                try
                {
                    if (camera.IsConnected && camera.StartGrabbing())
                    {
                        successCount++;
                    }
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"[CameraManager] 相机 {camera.Config.Name} 开始采集失败: {ex.Message}", "Camera");
                }
            }

            LogService.Instance.Info($"[CameraManager] 开始采集完成，成功 {successCount}", "Camera");
            return successCount;
        }

        /// <summary>
        /// 停止所有相机采集
        /// </summary>
        /// <returns>成功停止的相机数量</returns>
        public int StopGrabbingAll()
        {
            int successCount = 0;

            foreach (var camera in _cameras.Values)
            {
                try
                {
                    if (camera.IsGrabbing && camera.StopGrabbing())
                    {
                        successCount++;
                    }
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"[CameraManager] 相机 {camera.Config.Name} 停止采集失败: {ex.Message}", "Camera");
                }
            }

            LogService.Instance.Info($"[CameraManager] 停止采集完成，成功 {successCount}", "Camera");
            return successCount;
        }

        /// <summary>
        /// 触发所有相机（软触发）
        /// </summary>
        /// <returns>成功触发的相机数量</returns>
        public int TriggerAll()
        {
            int successCount = 0;

            foreach (var camera in _cameras.Values)
            {
                try
                {
                    if (camera.IsGrabbing && camera.TriggerOnce())
                    {
                        successCount++;
                    }
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"[CameraManager] 相机 {camera.Config.Name} 触发失败: {ex.Message}", "Camera");
                }
            }

            return successCount;
        }

        /// <summary>
        /// 触发指定的相机
        /// </summary>
        /// <param name="cameraNames">相机名称列表</param>
        /// <returns>成功触发的相机数量</returns>
        public int Trigger(params string[] cameraNames)
        {
            int successCount = 0;

            foreach (var name in cameraNames)
            {
                if (_cameras.TryGetValue(name, out var camera) && camera.IsGrabbing)
                {
                    try
                    {
                        if (camera.TriggerOnce())
                        {
                            successCount++;
                        }
                    }
                    catch (Exception ex)
                    {
                        LogService.Instance.Error($"[CameraManager] 相机 {name} 触发失败: {ex.Message}", "Camera");
                    }
                }
            }

            return successCount;
        }

        /// <summary>
        /// 触发指定采集卡上的所有相机
        /// </summary>
        /// <param name="cardIndex">采集卡索引</param>
        /// <returns>成功触发的相机数量</returns>
        public int TriggerCamerasOnCard(uint cardIndex)
        {
            var cameras = GetCamerasOnCard(cardIndex);
            int successCount = 0;

            foreach (var camera in cameras)
            {
                try
                {
                    if (camera.IsGrabbing && camera.TriggerOnce())
                    {
                        successCount++;
                    }
                }
                catch { }
            }

            return successCount;
        }

        /// <summary>
        /// 对所有相机执行操作
        /// </summary>
        /// <param name="action">要执行的操作</param>
        public void ForEach(Action<ICamera> action)
        {
            if (action == null)
                throw new ArgumentNullException(nameof(action));

            foreach (var camera in _cameras.Values)
            {
                try
                {
                    action(camera);
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"[CameraManager] 相机 {camera.Config.Name} 操作失败: {ex.Message}", "Camera");
                }
            }
        }

        /// <summary>
        /// 对指定类型相机执行操作
        /// </summary>
        /// <typeparam name="T">相机类型</typeparam>
        /// <param name="action">要执行的操作</param>
        public void ForEach<T>(Action<T> action) where T : class, ICamera
        {
            if (action == null)
                throw new ArgumentNullException(nameof(action));

            foreach (var camera in _cameras.Values.OfType<T>())
            {
                try
                {
                    action(camera);
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"[CameraManager] 相机 {camera.Config.Name} 操作失败: {ex.Message}", "Camera");
                }
            }
        }

        /// <summary>
        /// 对指定相机列表执行操作
        /// </summary>
        /// <param name="cameraNames">相机名称列表</param>
        /// <param name="action">要执行的操作</param>
        /// <returns>成功执行的数量</returns>
        public int ExecuteOnCameras(IEnumerable<string> cameraNames, Func<ICamera, bool> action)
        {
            if (action == null)
                throw new ArgumentNullException(nameof(action));

            int successCount = 0;

            foreach (var name in cameraNames)
            {
                if (_cameras.TryGetValue(name, out var camera))
                {
                    try
                    {
                        if (action(camera))
                        {
                            successCount++;
                        }
                    }
                    catch (Exception ex)
                    {
                        LogService.Instance.Error($"[CameraManager] 相机 {name} 执行操作失败: {ex.Message}", "Camera");
                    }
                }
            }

            return successCount;
        }

        #endregion

        #region 状态查询

        /// <summary>
        /// 获取所有已连接的相机
        /// </summary>
        /// <returns>已连接的相机列表</returns>
        public IReadOnlyList<ICamera> GetConnectedCameras()
        {
            return _cameras.Values.Where(c => c.IsConnected).ToList();
        }

        /// <summary>
        /// 获取所有正在采集的相机
        /// </summary>
        /// <returns>正在采集的相机列表</returns>
        public IReadOnlyList<ICamera> GetGrabbingCameras()
        {
            return _cameras.Values.Where(c => c.IsGrabbing).ToList();
        }

        /// <summary>
        /// 获取指定状态的相机
        /// </summary>
        /// <param name="status">相机状态</param>
        /// <returns>指定状态的相机列表</returns>
        public IReadOnlyList<ICamera> GetCamerasByStatus(CameraStatus status)
        {
            return _cameras.Values.Where(c => c.Status == status).ToList();
        }

        /// <summary>
        /// 获取相机状态统计
        /// </summary>
        /// <returns>状态统计字典</returns>
        public Dictionary<CameraStatus, int> GetStatusStatistics()
        {
            return _cameras.Values
                .GroupBy(c => c.Status)
                .ToDictionary(g => g.Key, g => g.Count());
        }

        /// <summary>
        /// 获取已连接的相机数量
        /// </summary>
        public int ConnectedCount => _cameras.Values.Count(c => c.IsConnected);

        /// <summary>
        /// 获取正在采集的相机数量
        /// </summary>
        public int GrabbingCount => _cameras.Values.Count(c => c.IsGrabbing);

        /// <summary>
        /// 检查所有相机是否都已连接
        /// </summary>
        public bool AllConnected => _cameras.Count > 0 && _cameras.Values.All(c => c.IsConnected);

        /// <summary>
        /// 检查所有相机是否都在采集
        /// </summary>
        public bool AllGrabbing => _cameras.Count > 0 && _cameras.Values.All(c => c.IsGrabbing);

        #endregion

        #region Bopixel 特定操作

        /// <summary>
        /// 配置所有 Bopixel 相机为软触发模式
        /// </summary>
        /// <param name="framePeriodUs">触发周期（微秒）</param>
        /// <param name="exposurePulseUs">曝光脉宽（微秒）</param>
        public void ConfigureAllBopixelSoftwareTrigger(double framePeriodUs = 10000, double exposurePulseUs = 1000)
        {
            ForEach<BopixelCamera>(camera =>
            {
                camera.ConfigureSoftwareTriggerMode(framePeriodUs, exposurePulseUs, 1);
            });
            LogService.Instance.Info("[CameraManager] 已配置所有Bopixel相机为软触发模式", "Camera");
        }

        /// <summary>
        /// 配置所有 Bopixel 相机为自由运行模式
        /// </summary>
        public void ConfigureAllBopixelFreeRun()
        {
            ForEach<BopixelCamera>(camera =>
            {
                camera.ConfigureFreeRunMode();
            });
            LogService.Instance.Info("[CameraManager] 已配置所有Bopixel相机为自由运行模式", "Camera");
        }

        /// <summary>
        /// 配置所有 Bopixel 相机为硬触发模式
        /// </summary>
        /// <param name="inputPort">输入端口</param>
        /// <param name="pulseNumber">脉冲数量</param>
        public void ConfigureAllBopixelHardwareTrigger(string inputPort = "IIN11", long pulseNumber = 1)
        {
            ForEach<BopixelCamera>(camera =>
            {
                camera.ConfigureHardwareTriggerMode(inputPort, 10000, 1000, pulseNumber);
            });
            LogService.Instance.Info($"[CameraManager] 已配置所有Bopixel相机为硬触发模式 (端口={inputPort})", "Camera");
        }

        /// <summary>
        /// 设置所有 Bopixel 相机的曝光时间
        /// </summary>
        /// <param name="exposureUs">曝光时间（微秒）</param>
        public void SetAllBopixelExposure(double exposureUs)
        {
            ForEach<BopixelCamera>(camera =>
            {
                camera.SetExposureTime(exposureUs);
            });
            LogService.Instance.Info($"[CameraManager] 已设置所有Bopixel相机曝光时间为 {exposureUs}us", "Camera");
        }

        /// <summary>
        /// 设置所有 Bopixel 相机的增益
        /// </summary>
        /// <param name="gain">增益值</param>
        public void SetAllBopixelGain(double gain)
        {
            ForEach<BopixelCamera>(camera =>
            {
                camera.SetGain(gain);
            });
            LogService.Instance.Info($"[CameraManager] 已设置所有Bopixel相机增益为 {gain}", "Camera");
        }

        #endregion

        #region 事件订阅

        private void SubscribeCameraEvents(ICamera camera)
        {
            camera.FrameArrived += OnCameraFrameArrived;
            camera.StatusChanged += OnCameraStatusChanged;
            camera.ErrorOccurred += OnCameraErrorOccurred;
        }

        private void UnsubscribeCameraEvents(ICamera camera)
        {
            camera.FrameArrived -= OnCameraFrameArrived;
            camera.StatusChanged -= OnCameraStatusChanged;
            camera.ErrorOccurred -= OnCameraErrorOccurred;
        }

        private void OnCameraFrameArrived(object? sender, FrameData frame)
        {
            if (sender is ICamera camera)
            {
                GlobalFrameArrived?.Invoke(this, new FrameGrabbedEventArgs(camera.Config.Name, frame));
            }
        }

        private void OnCameraStatusChanged(object? sender, CameraStatus newStatus)
        {
            if (sender is ICamera camera)
            {
                CameraStatusChanged?.Invoke(this,
                    new CameraStatusChangedEventArgs(camera.Config.Name, CameraStatus.Unknown, newStatus));
            }
        }

        private void OnCameraErrorOccurred(object? sender, CameraErrorEvents e)
        {
            GlobalErrorOccurred?.Invoke(this, e);
        }

        #endregion

        #region 配置管理

        /// <summary>
        /// 保存所有相机配置到文件夹
        /// </summary>
        /// <param name="configFolder">配置文件夹路径</param>
        public void SaveAllConfigs(string configFolder)
        {
            if (!System.IO.Directory.Exists(configFolder))
            {
                System.IO.Directory.CreateDirectory(configFolder);
            }

            foreach (var camera in _cameras.Values)
            {
                try
                {
                    var configPath = System.IO.Path.Combine(configFolder, $"{camera.Config.Name}.json");
                    // TODO: 实现配置序列化
                    LogService.Instance.Info($"[CameraManager] 已保存相机 {camera.Config.Name} 配置到 {configPath}", "Camera");
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"[CameraManager] 保存相机 {camera.Config.Name} 配置失败: {ex.Message}", "Camera");
                }
            }
        }

        /// <summary>
        /// 从文件夹加载所有相机配置
        /// </summary>
        /// <param name="configFolder">配置文件夹路径</param>
        public void LoadAllConfigs(string configFolder)
        {
            if (!System.IO.Directory.Exists(configFolder))
            {
                LogService.Instance.Warn($"[CameraManager] 配置文件夹不存在: {configFolder}", "Camera");
                return;
            }

            foreach (var camera in _cameras.Values)
            {
                try
                {
                    var configPath = System.IO.Path.Combine(configFolder, $"{camera.Config.Name}.json");
                    if (System.IO.File.Exists(configPath))
                    {
                        // TODO: 实现配置反序列化
                        LogService.Instance.Info($"[CameraManager] 已加载相机 {camera.Config.Name} 配置", "Camera");
                    }
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"[CameraManager] 加载相机 {camera.Config.Name} 配置失败: {ex.Message}", "Camera");
                }
            }
        }

        #endregion

        #region Dispose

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
        /// <param name="disposing">是否释放托管资源</param>
        protected virtual void Dispose(bool disposing)
        {
            if (_disposed) return;

            if (disposing)
            {
                LogService.Instance.Info("[CameraManager] 开始释放资源...", "Camera");

                // 取消枚举任务
                _enumerateCts?.Cancel();
                _enumerateCts?.Dispose();

                // 释放所有相机
                foreach (var camera in _cameras.Values)
                {
                    try
                    {
                        UnsubscribeCameraEvents(camera);
                        camera.Dispose();
                    }
                    catch (Exception ex)
                    {
                        LogService.Instance.Error($"[CameraManager] 释放相机 {camera.Config.Name} 失败: {ex.Message}", "Camera");
                    }
                }
                _cameras.Clear();

                // 释放所有工厂
                foreach (var factory in _factories.Values)
                {
                    if (factory is IDisposable disposable)
                    {
                        try
                        {
                            disposable.Dispose();
                        }
                        catch (Exception ex)
                        {
                            LogService.Instance.Error($"[CameraManager] 释放工厂失败: {ex.Message}", "Camera");
                        }
                    }
                }
                _factories.Clear();

                // 释放SDK资源
                BopixelSdkManager.Instance.Dispose();

                _availableDevices.Clear();

                LogService.Instance.Info("[CameraManager] 资源释放完成", "Camera");
            }

            _disposed = true;
        }

        /// <summary>
        /// 析构函数
        /// </summary>
        ~CameraManager()
        {
            Dispose(false);
        }

        #endregion

    }
}
