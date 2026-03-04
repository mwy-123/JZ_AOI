using Dm.util;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.Camera;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Globals.Camera.Bopixels;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.NinePointCali;
using JZNB.AOI.Model.Light;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Resource.Converters;
using JZNB.AOI.Service.DbService;
using JZNB.AOI.Service.Light;
using JZNB.AOI.Service.Turret;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Media.Media3D;

namespace JZNB.AOI.Service.Camera
{
    /// <summary>
    /// 相机服务实现类（核心功能部分）
    /// </summary>
    public class CameraService : ICameraService
    {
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
        /// 锁对象
        /// </summary>
        private readonly object _lockObject = new();

        /// <summary>
        /// 是否已释放
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// 设备枚举取消令牌源
        /// </summary>
        private CancellationTokenSource? _enumerateCts;


        private ILightService lightService;

        private ITurretService turretService;
        #endregion

        #region 属性

        /// <inheritdoc />
        public IReadOnlyDictionary<string, ICamera> Cameras => _cameras;

        /// <inheritdoc />
        public int CameraCount => _cameras.Count;


        /// <inheritdoc />
        public IReadOnlyCollection<string> RegisteredFactories => _factories.Keys.ToList();

        /// <inheritdoc />
        public bool IsInitialized => _factories.Count > 0;

        /// <inheritdoc />
        public string LogSource { get; } = "CameraService";

        /// <inheritdoc />
        public int ConnectedCount => _cameras.Values.Count(c => c.IsConnected);

        /// <inheritdoc />
        public int GrabbingCount => _cameras.Values.Count(c => c.IsGrabbing);

        /// <inheritdoc />
        public bool AllConnected => _cameras.Count > 0 && _cameras.Values.All(c => c.IsConnected);

        /// <inheritdoc />
        public bool AllGrabbing => _cameras.Count > 0 && _cameras.Values.All(c => c.IsGrabbing);

        #endregion

        #region 相机配置类型注册

        /// <summary>
        /// 配置类型注册表（类型名 -> 类型）
        /// </summary>
        private readonly Dictionary<string, Type> _configTypeRegistry = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// 连接类型到配置类型的映射
        /// </summary>
        private readonly Dictionary<ConnectionType, Type> _connectionTypeToConfigType = new();

        /// <inheritdoc />
        public IReadOnlyCollection<string> RegisteredConfigTypes => _configTypeRegistry.Keys.ToList();
        #endregion

        #region 事件

        /// <inheritdoc />
        public event EventHandler<ICamera>? CameraAdded;

        /// <inheritdoc />
        public event EventHandler<string>? CameraRemoved;

        /// <inheritdoc />
        public event EventHandler<IReadOnlyList<ICameraConfig>>? DevicesEnumerated;

        /// <inheritdoc />
        public event EventHandler<FrameGrabbedEventArgs>? GlobalFrameArrived;

        /// <inheritdoc />
        public event EventHandler<CameraErrorEvents>? GlobalErrorOccurred;

        /// <inheritdoc />
        public event EventHandler<CameraStatusChangedEventArgs>? CameraStatusChanged;

        #endregion

        #region 构造函数

        /// <summary>
        /// 构造函数
        /// </summary>
        public CameraService()
        {
            lightService = NavService.Services?.GetService<ILightService>();
            turretService = NavService.Services?.GetService<ITurretService>();

            // 默认注册 Bopixel 工厂
            RegisterFactory("Bopixel", new BopixelCameraFactory());
            LogService.Instance.Info("[CameraService] 相机服务已初始化", LogSource);

            // 初始化配置类型注册
            InitializeConfigTypeRegistry();

            // 从数据库加载相机数据并创建实例
            InitCamera();
        }

        /// <inheritdoc />
        public void RegisterConfigType<T>(string? typeName = null) where T : class, ICameraConfig, new()
        {
            var type = typeof(T);
            var name = typeName ?? type.Name;
            _configTypeRegistry[name] = type;
            LogService.Instance.Debug($"[CameraService] 注册配置类型: {name} -> {type.FullName}", LogSource);
        }

        /// <inheritdoc />
        public void RegisterConfigType<T>(ConnectionType connectionType) where T : class, ICameraConfig, new()
        {
            var type = typeof(T);
            _connectionTypeToConfigType[connectionType] = type;

            if (!_configTypeRegistry.ContainsKey(type.Name))
            {
                _configTypeRegistry[type.Name] = type;
            }

            LogService.Instance.Debug($"[CameraService] 注册配置类型: {connectionType} -> {type.FullName}", LogSource);
        }

        /// <inheritdoc />
        public Type? GetRegisteredConfigType(string typeName)
        {
            _configTypeRegistry.TryGetValue(typeName, out var type);
            return type;
        }

        /// <inheritdoc />
        public Type? GetRegisteredConfigType(ConnectionType connectionType)
        {
            _connectionTypeToConfigType.TryGetValue(connectionType, out var type);
            return type;
        }

        /// <summary>
        /// 初始化默认配置类型注册
        /// </summary>
        private void InitializeConfigTypeRegistry()
        {
            RegisterConfigType<BopixelCameraConfig>("bopixel");
            // 后续添加其他品牌时在这里注册
            // RegisterConfigType<HikCameraConfig>("Hik");
            // RegisterConfigType<BaslerCameraConfig>("Basler");


            LogService.Instance.Info($"[CameraService] 已注册 {_configTypeRegistry.Count} 个配置类型", LogSource);
        }

        /// <summary>
        /// 初始化 - 创建相机实例
        /// </summary>
        public void InitCamera()
        {
            List<BopixelCameraConfig>? bopixelCameraConfigs = GetCameraConfig<BopixelCameraConfig>();
            if (bopixelCameraConfigs != null)
            {
                foreach (var config in bopixelCameraConfigs)
                {
                    if (GetCamera(config.Name) == null)
                    {
                        CreateCamera(config);
                    }
                }
            }
        }

        #endregion

        #region 工厂管理

        /// <inheritdoc />
        public void RegisterFactory(string name, ICameraFactory factory)
        {
            if (string.IsNullOrEmpty(name))
                throw new ArgumentNullException(nameof(name));
            if (factory == null)
                throw new ArgumentNullException(nameof(factory));

            _factories.AddOrUpdate(name, factory, (key, old) =>
            {
                if (old is IDisposable disposable)
                {
                    disposable.Dispose();
                }
                return factory;
            });

            LogService.Instance.Info($"[CameraService] 已注册工厂: {name}", LogSource);
        }

        /// <inheritdoc />
        public void UnregisterFactory(string name)
        {
            if (_factories.TryRemove(name, out var factory))
            {
                if (factory is IDisposable disposable)
                {
                    disposable.Dispose();
                }
                LogService.Instance.Info($"[CameraService] 已注销工厂: {name}", LogSource);
            }
        }

        /// <inheritdoc />
        public ICameraFactory? GetFactory(string name)
        {
            _factories.TryGetValue(name, out var factory);
            return factory;
        }

        /// <inheritdoc />
        public TFactory? GetFactory<TFactory>() where TFactory : class, ICameraFactory
        {
            return _factories.Values.OfType<TFactory>().FirstOrDefault();
        }

        /// <inheritdoc />
        public BopixelCameraFactory? GetBopixelFactory()
        {
            return GetFactory("Bopixel") as BopixelCameraFactory;
        }

        /// <inheritdoc />
        public ICameraFactory? GetFactoryByConnectionType(ConnectionType connectionType)
        {
            return _factories.Values.FirstOrDefault(f => f.ConnectionType == connectionType);
        }

        #endregion

        #region 相机创建

        /// <inheritdoc />
        public ICamera? CreateCamera(ICameraConfig config)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));

            if (_cameras.ContainsKey(config.Name))
            {
                LogService.Instance.Warn($"[CameraService] 相机 {config.Name} 已存在，返回现有实例", LogSource);
                return _cameras[config.Name];
            }

            var factory = GetFactoryByConnectionType(config.ConnectionType);
            if (factory == null)
            {
                LogService.Instance.Error($"[CameraService] 未找到连接类型 {config.ConnectionType} 的工厂", LogSource);
                return null;
            }

            try
            {
                var camera = factory.CreateCamera(config);

                //判断是否需要连接
                bool shouldAutoConnect =
                    (config.CameraType == CameraType.RedLightCamera && GlobalData.CommonConfig.RedCameraEnable) && camera != null ||
                    (config.CameraType == CameraType.WhiteLightCamera && GlobalData.CommonConfig.WhiteCameraEnable && camera != null);

                if (shouldAutoConnect)
                {
                    Task.Run(() =>
                    {
                        camera.Connect();

                        // 图像显示 X/Y 方向翻转
                        camera.Adapter.SetString("ReverseX", camera.Config.IsXFlip.ToString(), ParameterLevel.Camera);
                        camera.Adapter.SetString("ReverseY", camera.Config.IsYFlip.ToString(), ParameterLevel.Camera);
                    });
                }

                RegisterCamera(camera);
                return camera;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraService] 创建相机 {config.Name} 失败: {ex.Message}", LogSource);
                return null;
            }
        }

        /// <inheritdoc />
        public BopixelCamera? CreateBopixelCamera(uint cardIndex, uint cameraIndex, string? name = null)
        {
            var id = name ?? $"Bopixel_Card{cardIndex}_Cam{cameraIndex}";

            if (_cameras.TryGetValue(id, out var existing))
            {
                LogService.Instance.Warn($"[CameraService] 相机 {id} 已存在，返回现有实例", LogSource);
                return existing as BopixelCamera;
            }

            var factory = GetBopixelFactory();
            if (factory == null)
            {
                LogService.Instance.Error("[CameraService] Bopixel工厂未注册", LogSource);
                return null;
            }

            try
            {
                var camera = (BopixelCamera)factory.CreateCamera(cardIndex, cameraIndex);

                if (!string.IsNullOrEmpty(name))
                {
                    camera.BopixelConfig.Name = name;
                }

                RegisterCamera(camera);
                return camera;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraService] 创建Bopixel相机 Card{cardIndex}_Cam{cameraIndex} 失败: {ex.Message}", LogSource);
                return null;
            }
        }

        /// <inheritdoc />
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

            LogService.Instance.Info($"[CameraService] 在采集卡 {cardIndex} 上创建了 {cameras.Count} 个相机", LogSource);
            return cameras;
        }

        /// <inheritdoc />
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
        private void RegisterCamera(ICamera camera)
        {
            if (camera == null)
            {
                LogService.Instance.Error($"相机创建失败", LogSource);
                return;
            }

            if (lightService.HasLight(camera.Config.CameraType))
            {
                camera.LightControl = lightService.GetLight(camera.Config.CameraType);
            }
            if (turretService.HasTurret(camera.Config.CameraType))
            {
                camera.MFTurret = turretService.GetTurret(camera.Config.CameraType);
            }

            if (_cameras.TryAdd(camera.Config.Name, camera))
            {
                SubscribeCameraEvents(camera);
                CameraAdded?.Invoke(this, camera);
                LogService.Instance.Info($"[CameraService] 已注册相机: {camera.Config.Name}", LogSource);
            }
            else
            {
                LogService.Instance.Warn($"[CameraService] 相机 {camera.Config.Name} 注册失败，可能已存在", LogSource);
            }
        }

        /// <inheritdoc />
        public void RegisterExternalCamera(ICamera camera)
        {
            RegisterCamera(camera);
        }

        #endregion

        #region 相机获取

        /// <summary>
        /// 根据相机唯一Key获取相机实例
        /// </summary>
        /// <param name="name">相机的唯一Key值</param>
        /// <returns>相机实例</returns>
        public ICamera? GetCamera(string name)
        {
            _cameras.TryGetValue(name, out var camera);
            return camera;
        }

        /// <summary>
        /// 根据相机类型获取相机实例
        /// </summary>
        /// <param name="cameraType">相机类型枚举</param>
        /// <returns>相机实例，如果不存在则返回 null</returns>
        public ICamera? GetCamera(CameraType cameraType)
        {
            string key = cameraType.ToString();
            _cameras.TryGetValue(key, out var camera);
            return camera;
        }

        /// <summary>
        /// 根据相机类型获取相机实例，并转换为指定类型
        /// </summary>
        /// <typeparam name="T">目标相机类型</typeparam>
        /// <param name="cameraType">相机类型枚举</param>
        /// <returns>指定类型的相机实例，如果不存在或类型不匹配则返回 null</returns>
        public T? GetCamera<T>(CameraType cameraType) where T : class, ICamera
        {
            return GetCamera(cameraType) as T;
        }




        /// <summary>
        /// 根据相机唯一Key获取相机实例
        /// 并转换为指定类型
        /// </summary>
        /// <typeparam name="T">指定相机类型</typeparam>
        /// <param name="name">相机的唯一Key值</param>
        /// <returns>相机实例</returns>
        public T? GetCamera<T>(string name) where T : class, ICamera
        {
            return GetCamera(name) as T;
        }

        /// <summary>
        /// 获取指定的 Bopixel 相机实例
        /// </summary>
        /// <param name="cardIndex">采集卡序号</param>
        /// <param name="cameraIndex">相机序号</param>
        /// <returns>Bopixel 相机实例</returns>
        public BopixelCamera? GetBopixelCamera(uint cardIndex, uint cameraIndex)
        {
            List<ICamera> cameras = GetAllCameras();
            if (cameras.Count == 0) return null;
            foreach (var cam in cameras)
            {
                if (cam is BopixelCamera bopixelCam)
                {
                    if (bopixelCam.CardIndex == cardIndex && bopixelCam.CameraIndex == cameraIndex)
                    {
                        return bopixelCam;
                    }
                }
            }
            return null;
        }

        /// <summary>
        /// 获取所有相机实例
        /// </summary>
        /// <returns>所有相机实例集合</returns>
        public List<ICamera> GetAllCameras()
        {
            return _cameras.Values.ToList();
        }

        /// <summary>
        /// 筛选指定类型的相机
        /// </summary>
        /// <typeparam name="T">相机类型</typeparam>
        /// <returns>指定类型的相机</returns>
        public List<T> GetCameras<T>() where T : class, ICamera
        {
            return _cameras.Values.OfType<T>().ToList();
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="cardIndex"></param>
        /// <returns></returns>
        public List<BopixelCamera> GetCamerasOnCard(uint cardIndex)
        {
            return _cameras.Values
                .OfType<BopixelCamera>()
                .Where(c => c.CardIndex == cardIndex)
                .OrderBy(c => c.CameraIndex)
                .ToList();
        }

        /// <inheritdoc />
        public bool ContainsCamera(string name)
        {
            return _cameras.ContainsKey(name);
        }

        /// <inheritdoc />
        public List<string> GetCameraKeys()
        {
            return _cameras.Keys.ToList();
        }

        #endregion

        #region 相机移除

        /// <inheritdoc />
        public bool RemoveCamera(string name, bool dispose = true)
        {
            if (_cameras.TryRemove(name, out var camera))
            {
                UnsubscribeCameraEvents(camera);

                if (dispose)
                {
                    try
                    {
                        camera.Dispose();
                    }
                    catch (Exception ex)
                    {
                        LogService.Instance.Error($"[CameraService] 释放相机 {name} 失败: {ex.Message}", LogSource);
                    }
                }

                CameraRemoved?.Invoke(this, name);
                LogService.Instance.Info($"[CameraService] 已移除相机: {name}", LogSource);
                return true;
            }
            return false;
        }

        /// <inheritdoc />
        public void RemoveAllCameras(bool dispose = true)
        {
            foreach (var name in _cameras.Keys.ToList())
            {
                RemoveCamera(name, dispose);
            }
            LogService.Instance.Info("[CameraService] 已移除所有相机", LogSource);
        }

        /// <inheritdoc />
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

        /// <inheritdoc />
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
                    LogService.Instance.Error($"[CameraService] 连接相机 {camera.Config.Name} 失败: {ex.Message}", LogSource);
                }
            }

            LogService.Instance.Info($"[CameraService] 连接完成，成功 {successCount}/{_cameras.Count}", LogSource);
            return successCount;
        }

        /// <inheritdoc />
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

            LogService.Instance.Info($"[CameraService] 异步连接完成，成功 {successCount}/{_cameras.Count}", LogSource);
            return successCount;
        }

        /// <inheritdoc />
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
                    LogService.Instance.Error($"[CameraService] 断开相机 {camera.Config.Name} 失败: {ex.Message}", LogSource);
                }
            }

            LogService.Instance.Info($"[CameraService] 断开完成，成功 {successCount}/{_cameras.Count}", LogSource);
            return successCount;
        }

        /// <inheritdoc />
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
                    LogService.Instance.Error($"[CameraService] 相机 {camera.Config.Name} 开始采集失败: {ex.Message}", LogSource);
                }
            }

            LogService.Instance.Info($"[CameraService] 开始采集完成，成功 {successCount}", LogSource);
            return successCount;
        }

        /// <inheritdoc />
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
                    LogService.Instance.Error($"[CameraService] 相机 {camera.Config.Name} 停止采集失败: {ex.Message}", LogSource);
                }
            }

            LogService.Instance.Info($"[CameraService] 停止采集完成，成功 {successCount}", LogSource);
            return successCount;
        }

        /// <inheritdoc />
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
                    LogService.Instance.Error($"[CameraService] 相机 {camera.Config.Name} 触发失败: {ex.Message}", LogSource);
                }
            }

            return successCount;
        }

        /// <inheritdoc />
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
                        LogService.Instance.Error($"[CameraService] 相机 {name} 触发失败: {ex.Message}", LogSource);
                    }
                }
            }

            return successCount;
        }

        /// <inheritdoc />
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

        /// <inheritdoc />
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
                    LogService.Instance.Error($"[CameraService] 相机 {camera.Config.Name} 操作失败: {ex.Message}", LogSource);
                }
            }
        }

        /// <inheritdoc />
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
                    LogService.Instance.Error($"[CameraService] 相机 {camera.Config.Name} 操作失败: {ex.Message}", LogSource);
                }
            }
        }

        /// <inheritdoc />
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
                        LogService.Instance.Error($"[CameraService] 相机 {name} 执行操作失败: {ex.Message}", LogSource);
                    }
                }
            }

            return successCount;
        }

        #endregion

        #region 查询字典里面是否有对应相机
        /// <summary>
        /// 判断相机字典中是否存在指定Key的相机
        /// </summary>
        /// <param name="key">Key值</param>
        /// <returns>true：字典中有这个相机  false：字典中没有这个相机</returns>
        public bool CheckCameraDictionaryExist(string key)
        {
            if (Cameras == null)
            {
                LogService.Instance.Error("相机字典未初始化");
                return false;
            }

            if (string.IsNullOrWhiteSpace(key))
            {
                LogService.Instance.Error("检测目标Key不能为空");
                return false;
            }
            return Cameras.ContainsKey(key);
        }

        /// <summary>
        /// 检查相机字典中是否存在指定类型的相机
        /// </summary>
        /// <param name="cameraType">相机类型枚举</param>
        /// <returns>true：存在该类型的相机  false：不存在</returns>
        public bool ContainsCamera(CameraType cameraType)
        {
            string key = cameraType.ToString();
            return _cameras.ContainsKey(key);
        }
        #endregion

        #region 状态查询

        /// <inheritdoc />
        public IReadOnlyList<ICamera> GetConnectedCameras()
        {
            return _cameras.Values.Where(c => c.IsConnected).ToList();
        }

        /// <inheritdoc />
        public IReadOnlyList<ICamera> GetGrabbingCameras()
        {
            return _cameras.Values.Where(c => c.IsGrabbing).ToList();
        }

        /// <inheritdoc />
        public IReadOnlyList<ICamera> GetCamerasByStatus(CameraStatus status)
        {
            return _cameras.Values.Where(c => c.Status == status).ToList();
        }

        /// <inheritdoc />
        public Dictionary<CameraStatus, int> GetStatusStatistics()
        {
            return _cameras.Values
                .GroupBy(c => c.Status)
                .ToDictionary(g => g.Key, g => g.Count());
        }

        #endregion

        #region 镜头相关

        /// <summary>
        /// 根据相机key值取图
        /// </summary>
        /// <param name="cameraKey">相机唯一标识</param>
        /// <returns>FrameData (图像帧数据</returns>
        public FrameData GetImageByCameraKey(string cameraKey)
        {
            var cam = GetCamera(cameraKey);
            var data = cam.GrabOne(500);
            return data;

        }


        /// <summary>
        /// 根据相机key值获取镜头信息（返回镜头list）
        /// </summary>
        /// <param name="cameraKey">相机唯一标识</param>
        /// <returns>List<LensConfig> (镜头配置列表</returns>
        public List<LensConfig> GetLensListByCameraKey(string cameraKey)
        {
            return new List<LensConfig>();
        }

        /// <summary>
        /// 根据相机key值和镜头key值获取相机的偏移量/镜头的偏移量
        /// </summary>
        /// <param name="cameraKey">相机唯一标识</param>
        /// <param name="lensKey">镜头唯一标识</param>
        /// <returns>CamLensOffsetInfo</returns>
        public CamLensOffsetInfo GetOffsetByCameraAndLens(string cameraKey, string lensKey)
        {
            return new CamLensOffsetInfo();
        }

        /// <summary>
        /// 根据相机Key值和镜头Key值获取图像像素对应机械坐标的关系（像素当量）
        /// </summary>
        /// <param name="cameraKey">相机唯一标识</param>
        /// <param name="lensKey">镜头唯一标识</param>
        /// <returns>double (像素当量值，单位如 mm/pixel</returns>
        public (double X, double Y) GetPixelEquivalentByCameraAndLens(string cameraKey, string lensKey)
        {
            ICamera? camera = GetCamera(cameraKey);

            if (camera != null)
            {
                LensConfig res = camera.MFTurret.TurretConfig.LensList.Where(s => s.Name == lensKey).First();
                if (null != res)
                {
                    return (res.PixelSizeCaliResult.PixelSizeX, res.PixelSizeCaliResult.PixelSizeY);
                }

            }
            return (-1, -1);
        }

        public Position2D GetPixelEquivalentByCameraAndLens(CameraType cameraKey, Magnification lensKey)
        {
            Position2D position2D = new Position2D();
            ICamera camera = GetCamera(cameraKey);
            if (camera != null)
            {
                LensConfig res = camera.MFTurret.TurretConfig.LensList.Where(s => s.Magnification == lensKey).First();
                if (null != res)
                {
                    position2D.X = res.PixelSizeCaliResult.PixelSizeX;
                    position2D.Y = res.PixelSizeCaliResult.PixelSizeY;
                }
            }
            return position2D;
        }


        /// <summary>
        /// 根据相机Key值和镜头Key值切换到该镜头
        /// </summary>
        /// <param name="cameraKey">相机唯一标识</param>
        /// <param name="lensKey">镜头唯一标识</param>
        /// <returns>切换是否成功</returns>
        public bool SwitchToLens(string cameraKey, string lensKey)
        {
            ICamera camera = GetCamera(cameraKey);
            if (camera != null)
            {
                LensConfig? magnification = camera.MFTurret?.TurretConfig?.LensList?
                    .Where(s => lensKey.Contains(s.Magnification.GetDescription()))
                    .FirstOrDefault();
                if (magnification != null)
                {
                    camera?.MFTurret?.MoveDesignateLens(magnification.Magnification);
                    return true;
                }
                else
                {
                    return false;
                }
            }
            else
            {
                return false;
            }

        }


        public (double Width, double Height) GetCameraImageSize(CameraType cameraType)
        {
            ICamera camera = GetCamera(cameraType);
            if (camera != null)
            {
                return (camera.Config.Width, camera.Config.Height);
            }
            else
            {
                return (-1, -1);
            }
        }
        #endregion

        #region Bopixel 特定操作

        /// <inheritdoc />
        public void ConfigureAllBopixelSoftwareTrigger(double framePeriodUs = 10000, double exposurePulseUs = 1000)
        {
            ForEach<BopixelCamera>(camera =>
            {
                camera.ConfigureSoftwareTriggerMode(framePeriodUs, exposurePulseUs, 1);
            });
            LogService.Instance.Info("[CameraService] 已配置所有Bopixel相机为软触发模式", LogSource);
        }

        /// <inheritdoc />
        public void ConfigureAllBopixelFreeRun()
        {
            ForEach<BopixelCamera>(camera =>
            {
                camera.ConfigureFreeRunMode();
            });
            LogService.Instance.Info("[CameraService] 已配置所有Bopixel相机为自由运行模式", LogSource);
        }

        /// <inheritdoc />
        public void ConfigureAllBopixelHardwareTrigger(string inputPort = "IIN11", long pulseNumber = 1)
        {
            ForEach<BopixelCamera>(camera =>
            {
                camera.ConfigureHardwareTriggerMode(inputPort, 10000, 1000, pulseNumber);
            });
            LogService.Instance.Info($"[CameraService] 已配置所有Bopixel相机为硬触发模式 (端口={inputPort})", LogSource);
        }

        /// <inheritdoc />
        public void SetAllBopixelExposure(double exposureUs)
        {
            ForEach<BopixelCamera>(camera =>
            {
                camera.SetExposureTime(exposureUs);
            });
            LogService.Instance.Info($"[CameraService] 已设置所有Bopixel相机曝光时间为 {exposureUs}us", LogSource);
        }

        /// <inheritdoc />
        public void SetAllBopixelGain(double gain)
        {
            ForEach<BopixelCamera>(camera =>
            {
                camera.SetGain(gain);
            });
            LogService.Instance.Info($"[CameraService] 已设置所有Bopixel相机增益为 {gain}", LogSource);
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

        #region 数据库查询相机参数（泛型方法）

        /// <inheritdoc />
        public T? GetCameraConfig<T>(string cameraName) where T : class, ICameraConfig, new()
        {
            if (string.IsNullOrWhiteSpace(cameraName))
            {
                LogService.Instance.Error("查询失败：相机名称不能为空", LogSource);
                return null;
            }

            try
            {
                var config = BaseDBService<T>.Instance?.Context
                    .Queryable<T>()
                    .Where(c => c.Name == cameraName)
                    .First();

                if (config == null)
                {
                    LogService.Instance.Warn($"[CameraService] 未找到相机配置: {cameraName} (Type: {typeof(T).Name})", LogSource);
                }
                else
                {
                    LogService.Instance.Debug($"[CameraService] 已加载相机配置: {cameraName}", LogSource);
                }

                return config;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraService] 查询相机配置失败: {ex.Message}", LogSource);
                return null;
            }
        }

        /// <inheritdoc />
        public List<T>? GetCameraConfig<T>() where T : class, ICameraConfig, new()
        {
            try
            {
                var config = BaseDBService<T>.Instance?.Context
                    .Queryable<T>()
                    .ToList();

                if (config == null)
                {
                    LogService.Instance.Warn($"[CameraService] 未找到相机配置: (Type: {typeof(T).Name})", LogSource);
                }
                else
                {
                    LogService.Instance.Debug($"[CameraService] 已加载相机配置: (Type: {typeof(T).Name})", LogSource);
                }

                return config;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraService] 查询相机配置失败: {ex.Message}", LogSource);
                return null;
            }
        }

        /// <inheritdoc />
        public T? GetCameraConfigById<T>(int id) where T : class, ICameraConfig, new()
        {
            if (id <= 0)
            {
                LogService.Instance.Error("查询失败：ID必须大于0", LogSource);
                return null;
            }

            try
            {
                return BaseDBService<T>.Instance?.Context
                    .Queryable<T>()
                    .InSingle(id);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraService] 根据ID查询相机配置失败: {ex.Message}", LogSource);
                return null;
            }
        }

        /// <inheritdoc />
        public List<T> GetAllCameraConfigs<T>() where T : class, ICameraConfig, new()
        {
            try
            {
                var configs = BaseDBService<T>.Instance?.Context
                    .Queryable<T>()
                    .ToList();

                LogService.Instance.Info($"[CameraService] 从数据库加载了 {configs?.Count ?? 0} 个 {typeof(T).Name} 配置", LogSource);

                return configs ?? new List<T>();
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraService] 查询所有相机配置失败: {ex.Message}", LogSource);
                return new List<T>();
            }
        }

        /// <inheritdoc />
        public bool IsCameraConfigExists<T>(string cameraName) where T : class, ICameraConfig, new()
        {
            if (string.IsNullOrWhiteSpace(cameraName))
                return false;

            try
            {
                return BaseDBService<T>.Instance?.Context
                    .Queryable<T>()
                    .Where(c => c.Name == cameraName)
                    .Any() ?? false;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraService] 检查相机配置是否存在失败: {ex.Message}", LogSource);
                return false;
            }
        }

        #endregion

        #region 数据库查询相机参数（通过类型名动态查询）

        /// <inheritdoc />
        public ICameraConfig? GetCameraConfig(string typeName, string cameraName)
        {
            if (string.IsNullOrWhiteSpace(typeName))
            {
                LogService.Instance.Error("查询失败：类型名称不能为空", LogSource);
                return null;
            }

            if (string.IsNullOrWhiteSpace(cameraName))
            {
                LogService.Instance.Error("查询失败：相机名称不能为空", LogSource);
                return null;
            }

            var configType = GetRegisteredConfigType(typeName);
            if (configType == null)
            {
                LogService.Instance.Error($"[CameraService] 未注册的配置类型: {typeName}", LogSource);
                return null;
            }

            return GetCameraConfigByType(configType, cameraName);
        }

        /// <inheritdoc />
        public ICameraConfig? GetCameraConfig(ConnectionType connectionType, string cameraName)
        {
            if (string.IsNullOrWhiteSpace(cameraName))
            {
                LogService.Instance.Error("查询失败：相机名称不能为空", LogSource);
                return null;
            }

            var configType = GetRegisteredConfigType(connectionType);
            if (configType == null)
            {
                LogService.Instance.Error($"[CameraService] 未注册连接类型 {connectionType} 对应的配置类型", LogSource);
                return null;
            }

            return GetCameraConfigByType(configType, cameraName);
        }

        /// <summary>
        /// 根据Type对象动态查询配置（反射方式）
        /// </summary>
        private ICameraConfig? GetCameraConfigByType(Type configType, string cameraName)
        {
            try
            {
                var method = typeof(CameraService)
                    .GetMethod(nameof(GetCameraConfig), 1, new[] { typeof(string) });

                if (method == null)
                {
                    LogService.Instance.Error("[CameraService] 未找到泛型查询方法", LogSource);
                    return null;
                }

                var genericMethod = method.MakeGenericMethod(configType);
                return genericMethod.Invoke(this, new object[] { cameraName }) as ICameraConfig;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraService] 动态查询配置失败: {ex.Message}", LogSource);
                return null;
            }
        }

        /// <inheritdoc />
        public List<ICameraConfig> GetAllCameraConfigsAllTypes()
        {
            var allConfigs = new List<ICameraConfig>();

            foreach (var configType in _configTypeRegistry.Values.Distinct())
            {
                try
                {
                    var configs = GetAllCameraConfigsByType(configType);
                    allConfigs.AddRange(configs);
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"[CameraService] 查询 {configType.Name} 配置失败: {ex.Message}", LogSource);
                }
            }

            return allConfigs;
        }

        /// <summary>
        /// 根据Type获取所有配置（反射方式）
        /// </summary>
        private List<ICameraConfig> GetAllCameraConfigsByType(Type configType)
        {
            try
            {
                var method = typeof(CameraService)
                    .GetMethod(nameof(GetAllCameraConfigs), 1, Type.EmptyTypes);

                if (method == null)
                    return new List<ICameraConfig>();

                var genericMethod = method.MakeGenericMethod(configType);
                var result = genericMethod.Invoke(this, null);

                if (result is IEnumerable<ICameraConfig> configs)
                {
                    return configs.ToList();
                }

                return new List<ICameraConfig>();
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraService] 动态查询所有配置失败: {ex.Message}", LogSource);
                return new List<ICameraConfig>();
            }
        }

        #endregion

        #region 数据库保存/更新相机参数（泛型方法）

        /// <inheritdoc />
        public bool SaveCameraConfig<T>(T config) where T : class, ICameraConfig, new()
        {
            if (config == null)
            {
                LogService.Instance.Error("保存失败：配置不能为空", LogSource);
                return false;
            }

            try
            {
                int result;
                if (!string.IsNullOrEmpty(config.Name))
                {
                    result = BaseDBService<T>.Instance?.Context
                        .Updateable(config)
                        .ExecuteCommand() ?? 0;

                    if (result > 0)
                    {
                        LogService.Instance.Info($"[CameraService] 更新相机配置成功: {config.Name}", LogSource);
                    }
                }
                else
                {
                    result = BaseDBService<T>.Instance?.Context
                        .Insertable(config)
                        .ExecuteReturnIdentity() ?? 0;

                    if (result > 0)
                    {
                        LogService.Instance.Info($"[CameraService] 新增相机配置成功: {config.Name}, ID={result}", LogSource);
                    }
                }

                return result > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraService] 保存相机配置失败: {ex.Message}", LogSource);
                return false;
            }
        }

        /// <inheritdoc />
        public bool SaveCameraConfig(ICameraConfig config)
        {
            if (config == null)
            {
                LogService.Instance.Error("保存失败：配置不能为空", LogSource);
                return false;
            }

            return config switch
            {
                BopixelCameraConfig bopixelConfig => SaveCameraConfig(bopixelConfig),
                // 后续添加其他类型
                // HikCameraConfig hikConfig => SaveCameraConfig(hikConfig),
                _ => SaveCameraConfigByReflection(config)
            };
        }

        /// <summary>
        /// 通过反射保存配置（通用方法）
        /// </summary>
        private bool SaveCameraConfigByReflection(ICameraConfig config)
        {
            try
            {
                var configType = config.GetType();
                var method = typeof(CameraService)
                    .GetMethods()
                    .FirstOrDefault(m => m.Name == nameof(SaveCameraConfig)
                        && m.IsGenericMethod
                        && m.GetParameters().Length == 1);

                if (method == null)
                {
                    LogService.Instance.Error("[CameraService] 未找到泛型保存方法", LogSource);
                    return false;
                }

                var genericMethod = method.MakeGenericMethod(configType);
                var result = genericMethod.Invoke(this, new object[] { config });
                return result is bool b && b;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraService] 反射保存配置失败: {ex.Message}", LogSource);
                return false;
            }
        }

        /// <inheritdoc />
        public int SaveCameraConfigs<T>(IEnumerable<T> configs) where T : class, ICameraConfig, new()
        {
            if (configs == null || !configs.Any())
                return 0;

            int successCount = 0;
            foreach (var config in configs)
            {
                if (SaveCameraConfig(config))
                {
                    successCount++;
                }
            }

            LogService.Instance.Info($"[CameraService] 批量保存 {typeof(T).Name} 配置完成: {successCount}/{configs.Count()}", LogSource);
            return successCount;
        }

        /// <inheritdoc />
        public bool UpdateCameraConfig<T>(int id, Action<T> updateAction) where T : class, ICameraConfig, new()
        {
            if (id <= 0 || updateAction == null)
                return false;

            try
            {
                var config = BaseDBService<T>.Instance?.Context
                    .Queryable<T>()
                    .InSingle(id);

                if (config == null)
                {
                    LogService.Instance.Warn($"[CameraService] 未找到要更新的相机配置: ID={id}", LogSource);
                    return false;
                }

                updateAction(config);

                var result = BaseDBService<T>.Instance?.Context
                    .Updateable(config)
                    .ExecuteCommand() ?? 0;

                return result > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraService] 更新相机配置失败: {ex.Message}", LogSource);
                return false;
            }
        }

        /// <inheritdoc />
        public bool UpdateCameraConfigColumns<T>(string cameraName, Expression<Func<T, T>> columns)
            where T : class, ICameraConfig, new()
        {
            if (string.IsNullOrWhiteSpace(cameraName) || columns == null)
                return false;

            try
            {
                var result = BaseDBService<T>.Instance?.Context
                    .Updateable<T>()
                    .SetColumns(columns)
                    .Where(c => c.Name == cameraName)
                    .ExecuteCommand() ?? 0;

                return result > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraService] 更新相机配置列失败: {ex.Message}", LogSource);
                return false;
            }
        }

        #endregion

        #region 数据库删除相机参数（泛型方法）

        /// <inheritdoc />
        public bool DeleteCameraConfig<T>(string name) where T : class, ICameraConfig, new()
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }

            try
            {
                var result = BaseDBService<T>.Instance?.Context
                    .Deleteable<T>()
                    .Where(c => c.Name == name)
                    .ExecuteCommand() ?? 0;

                if (result > 0)
                {
                    LogService.Instance.Info($"[CameraService] 删除 {typeof(T).Name} ", LogSource);
                }

                return result > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraService] 删除相机配置失败: {ex.Message}", LogSource);
                return false;
            }
        }

        /// <inheritdoc />
        public bool DeleteCameraConfigByName<T>(string cameraName) where T : class, ICameraConfig, new()
        {
            if (string.IsNullOrWhiteSpace(cameraName))
            {
                LogService.Instance.Error("删除失败：相机名称不能为空", LogSource);
                return false;
            }

            try
            {
                var result = BaseDBService<T>.Instance?.Context
                    .Deleteable<T>()
                    .Where(c => c.Name == cameraName)
                    .ExecuteCommand() ?? 0;

                if (result > 0)
                {
                    LogService.Instance.Info($"[CameraService] 删除相机配置成功: {cameraName}", LogSource);
                }

                return result > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraService] 删除相机配置失败: {ex.Message}", LogSource);
                return false;
            }
        }

        /// <inheritdoc />
        public int DeleteCameraConfigs<T>(Expression<Func<T, bool>> predicate) where T : class, ICameraConfig, new()
        {
            if (predicate == null)
            {
                LogService.Instance.Error("删除失败：条件不能为空", LogSource);
                return 0;
            }

            try
            {
                var result = BaseDBService<T>.Instance?.Context
                    .Deleteable<T>()
                    .Where(predicate)
                    .ExecuteCommand() ?? 0;

                LogService.Instance.Info($"[CameraService] 条件删除 {typeof(T).Name} 配置完成: {result} 条", LogSource);
                return result;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraService] 条件删除相机配置失败: {ex.Message}", LogSource);
                return 0;
            }
        }

        #endregion

        #region 从数据库加载相机并创建（泛型方法）

        /// <inheritdoc />
        public int LoadAndCreateCamerasFromDatabase<T>(bool autoConnect = false) where T : class, ICameraConfig, new()
        {
            var configs = GetAllCameraConfigs<T>();
            if (configs.Count == 0)
            {
                LogService.Instance.Warn($"[CameraService] 数据库中没有 {typeof(T).Name} 配置", LogSource);
                return 0;
            }

            int successCount = 0;
            foreach (var config in configs)
            {
                try
                {
                    var camera = CreateCamera(config);
                    if (camera != null)
                    {
                        successCount++;
                        if (autoConnect)
                        {
                            camera.Connect();
                        }
                    }
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"[CameraService] 创建相机 {config.Name} 失败: {ex.Message}", LogSource);
                }
            }

            LogService.Instance.Info($"[CameraService] 从数据库加载并创建 {typeof(T).Name} 相机完成: {successCount}/{configs.Count}", LogSource);
            return successCount;
        }

        /// <inheritdoc />
        public int LoadAndCreateAllCamerasFromDatabase(bool autoConnect = false)
        {
            int totalSuccess = 0;

            foreach (var configType in _configTypeRegistry.Values.Distinct())
            {
                try
                {
                    var configs = GetAllCameraConfigsByType(configType);
                    foreach (var config in configs)
                    {
                        try
                        {
                            var camera = CreateCamera(config);
                            if (camera != null)
                            {
                                totalSuccess++;
                                if (autoConnect)
                                {
                                    camera.Connect();
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            LogService.Instance.Error($"[CameraService] 创建相机 {config.Name} 失败: {ex.Message}", LogSource);
                        }
                    }
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"[CameraService] 加载 {configType.Name} 类型相机失败: {ex.Message}", LogSource);
                }
            }

            LogService.Instance.Info($"[CameraService] 从数据库加载并创建所有相机完成: {totalSuccess}", LogSource);
            return totalSuccess;
        }

        /// <inheritdoc />
        public ICamera? LoadAndCreateCameraFromDatabase<T>(string cameraName, bool autoConnect = false)
            where T : class, ICameraConfig, new()
        {
            var config = GetCameraConfig<T>(cameraName);
            if (config == null)
            {
                LogService.Instance.Warn($"[CameraService] 数据库中未找到相机配置: {cameraName}", LogSource);
                return null;
            }

            var camera = CreateCamera(config);
            if (camera != null && autoConnect)
            {
                camera.Connect();
            }

            return camera;
        }

        /// <inheritdoc />
        public bool SyncCameraConfigToDatabase<T>(string cameraName) where T : class, ICameraConfig, new()
        {
            if (!_cameras.TryGetValue(cameraName, out var camera))
            {
                LogService.Instance.Warn($"[CameraService] 未找到运行中的相机: {cameraName}", LogSource);
                return false;
            }

            if (camera.Config is T typedConfig)
            {
                return SaveCameraConfig(typedConfig);
            }

            LogService.Instance.Error($"[CameraService] 相机配置类型不匹配: 期望 {typeof(T).Name}", LogSource);
            return false;
        }

        /// <inheritdoc />
        public int SyncAllCameraConfigsToDatabase()
        {
            int successCount = 0;
            foreach (var camera in _cameras.Values)
            {
                if (SaveCameraConfig(camera.Config))
                {
                    successCount++;
                }
            }

            LogService.Instance.Info($"[CameraService] 同步所有相机配置到数据库完成: {successCount}/{_cameras.Count}", LogSource);
            return successCount;
        }

        #endregion

        #region 配置管理

        /// <inheritdoc />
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
                    LogService.Instance.Info($"[CameraService] 已保存相机 {camera.Config.Name} 配置到 {configPath}", LogSource);
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"[CameraService] 保存相机 {camera.Config.Name} 配置失败: {ex.Message}", LogSource);
                }
            }
        }

        /// <inheritdoc />
        public void LoadAllConfigs(string configFolder)
        {
            if (!System.IO.Directory.Exists(configFolder))
            {
                LogService.Instance.Warn($"[CameraService] 配置文件夹不存在: {configFolder}", LogSource);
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
                        LogService.Instance.Info($"[CameraService] 已加载相机 {camera.Config.Name} 配置", LogSource);
                    }
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"[CameraService] 加载相机 {camera.Config.Name} 配置失败: {ex.Message}", LogSource);
                }
            }
        }

        #endregion

        #region Dispose

        /// <inheritdoc />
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
            if (_disposed) return;

            if (disposing)
            {
                LogService.Instance.Info("[CameraService] 开始释放资源...", LogSource);

                _enumerateCts?.Cancel();
                _enumerateCts?.Dispose();

                foreach (var camera in _cameras.Values)
                {
                    try
                    {
                        UnsubscribeCameraEvents(camera);
                        camera?.StopGrabbing();
                        camera?.Disconnect();
                        camera?.Dispose();
                    }
                    catch (Exception ex)
                    {
                        LogService.Instance.Error($"[CameraService] 释放相机 {camera.Config.Name} 失败: {ex.Message}", LogSource);
                    }
                }
                _cameras.Clear();

                BopixelSdkManager.Instance.Dispose();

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
                            LogService.Instance.Error($"[CameraService] 释放工厂失败: {ex.Message}", LogSource);
                        }
                    }
                }
                _factories.Clear();


                LogService.Instance.Info("[CameraService] 资源释放完成", LogSource);
            }

            _disposed = true;
        }

        public Position3D GetCameraLensOffset(string cameraKey, string lensKey, string targetCameraKey, string targetLensKey)
        {
            //throw new NotImplementedException();
            return null;
        }

        /// <summary>
        /// 析构函数
        /// </summary>
        ~CameraService()
        {
        }

        #endregion
    }
}