using JZNB.AOI.Camera.Abstractions;
using JZNB.AOI.Camera.Parameters;
using JZNB.AOI.Common;
using JZNB.AOI.Service;  
using JZNB.AOI.Logging;
using PHAI.SEMI.AOI.DAL;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;

namespace JZNB.AOI.Camera.Manager
{
    /// <summary>
    /// 相机管理器（数据库操作部分）
    /// </summary>
    public partial class CameraManager
    {
        #region 相机配置类型注册

        /// <summary>
        /// 配置类型注册表（类型名 -> 类型）
        /// </summary>
        private readonly Dictionary<string, Type> _configTypeRegistry = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// 连接类型到配置类型的映射
        /// </summary>
        private readonly Dictionary<ConnectionType, Type> _connectionTypeToConfigType = new();

        /// <summary>
        /// 注册相机配置类型（通过类型名）
        /// </summary>
        /// <typeparam name="T">配置类型</typeparam>
        /// <param name="typeName">类型名称（可选，默认使用类名）</param>
        public void RegisterConfigType<T>(string? typeName = null) where T : class, ICameraConfig, new()
        {
            var type = typeof(T);
            var name = typeName ?? type.Name;
            _configTypeRegistry[name] = type;
            LogService.Instance.Debug($"[CameraManager] 注册配置类型: {name} -> {type.FullName}", LogSource);
        }

        /// <summary>
        /// 注册相机配置类型（通过连接类型）
        /// </summary>
        /// <typeparam name="T">配置类型</typeparam>
        /// <param name="connectionType">连接类型</param>
        public void RegisterConfigType<T>(ConnectionType connectionType) where T : class, ICameraConfig, new()
        {
            var type = typeof(T);
            _connectionTypeToConfigType[connectionType] = type;

            // 同时注册类型名
            if (!_configTypeRegistry.ContainsKey(type.Name))
            {
                _configTypeRegistry[type.Name] = type;
            }

            LogService.Instance.Debug($"[CameraManager] 注册配置类型: {connectionType} -> {type.FullName}", LogSource);
        }

        /// <summary>
        /// 获取已注册的配置类型
        /// </summary>
        /// <param name="typeName">类型名称</param>
        /// <returns>类型，未找到返回null</returns>
        public Type? GetRegisteredConfigType(string typeName)
        {
            _configTypeRegistry.TryGetValue(typeName, out var type);
            return type;
        }

        /// <summary>
        /// 获取已注册的配置类型（通过连接类型）
        /// </summary>
        /// <param name="connectionType">连接类型</param>
        /// <returns>类型，未找到返回null</returns>
        public Type? GetRegisteredConfigType(ConnectionType connectionType)
        {
            _connectionTypeToConfigType.TryGetValue(connectionType, out var type);
            return type;
        }

        /// <summary>
        /// 获取所有已注册的配置类型名称
        /// </summary>
        public IReadOnlyCollection<string> RegisteredConfigTypes => _configTypeRegistry.Keys.ToList();

        /// <summary>
        /// 初始化默认配置类型注册
        /// </summary>
        private void InitializeConfigTypeRegistry()
        {
            // 注册 Bopixel 配置类型
            //RegisterConfigType<BopixelCameraConfig>(ConnectionType.FrameGrabber);
            RegisterConfigType<BopixelCameraConfig>("bopixel");

            // 后续添加其他品牌时在这里注册
            // RegisterConfigType<HikCameraConfig>(ConnectionType.DirectConnect);
            // RegisterConfigType<HikCameraConfig>("Hik");
            // RegisterConfigType<BaslerCameraConfig>("Basler");

            LogService.Instance.Info($"[CameraManager] 已注册 {_configTypeRegistry.Count} 个配置类型", LogSource);
        }

        #endregion

        #region 数据库查询相机参数（泛型方法）

        /// <summary>
        /// 根据相机名称从数据库查询相机配置（泛型版本）
        /// </summary>
        /// <typeparam name="T">配置类型</typeparam>
        /// <param name="cameraName">相机名称</param>
        /// <returns>相机配置，未找到返回null</returns>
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
                    LogService.Instance.Warn($"[CameraManager] 未找到相机配置: {cameraName} (Type: {typeof(T).Name})", LogSource);
                }
                else
                {
                    LogService.Instance.Debug($"[CameraManager] 已加载相机配置: {cameraName}", LogSource);
                }

                return config;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraManager] 查询相机配置失败: {ex.Message}", LogSource);
                return null;
            }
        }

        /// <summary>
        /// 根据泛型类型  返回该相机类型的所有参数
        /// </summary>
        /// <typeparam name="T">配置类型</typeparam>
        /// <returns>相机配置集合</returns>
        public List<T>? GetCameraConfig<T>() where T : class, ICameraConfig, new()
        {
            try
            {
                var config = BaseDBService<T>.Instance?.Context
                    .Queryable<T>()
                    .ToList();

                if (config == null)
                {
                    LogService.Instance.Warn($"[CameraManager] 未找到相机配置: (Type: {typeof(T).Name})", LogSource);
                }
                else
                {
                    LogService.Instance.Debug($"[CameraManager] 已加载相机配置: (Type: {typeof(T).Name})", LogSource);
                }

                return config;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraManager] 查询相机配置失败: {ex.Message}", LogSource);
                return null;
            }
        }

        /// <summary>
        /// 根据ID从数据库查询相机配置（泛型版本）
        /// </summary>
        /// <typeparam name="T">配置类型</typeparam>
        /// <param name="id">数据库主键ID</param>
        /// <returns>相机配置，未找到返回null</returns>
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
                LogService.Instance.Error($"[CameraManager] 根据ID查询相机配置失败: {ex.Message}", LogSource);
                return null;
            }
        }

        /// <summary>
        /// 获取所有相机配置（泛型版本）
        /// </summary>
        /// <typeparam name="T">配置类型</typeparam>
        /// <returns>相机配置列表</returns>
        public List<T> GetAllCameraConfigs<T>() where T : class, ICameraConfig, new()
        {
            try
            {
                var configs = BaseDBService<T>.Instance?.Context
                    .Queryable<T>()
                    .ToList();

                LogService.Instance.Info($"[CameraManager] 从数据库加载了 {configs?.Count ?? 0} 个 {typeof(T).Name} 配置", LogSource);

                return configs ?? new List<T>();
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraManager] 查询所有相机配置失败: {ex.Message}", LogSource);
                return new List<T>();
            }
        }

        /// <summary>
        /// 检查相机配置是否存在（泛型版本）
        /// </summary>
        /// <typeparam name="T">配置类型</typeparam>
        /// <param name="cameraName">相机名称</param>
        /// <returns>是否存在</returns>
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
                LogService.Instance.Error($"[CameraManager] 检查相机配置是否存在失败: {ex.Message}", LogSource);
                return false;
            }
        }

        #endregion

        #region 数据库查询相机参数（通过类型名动态查询）

        /// <summary>
        /// 根据类型名和相机名称查询配置
        /// </summary>
        /// <param name="typeName">配置类型名称（如 "BopixelCameraConfig" 或 "Bopixel"）</param>
        /// <param name="cameraName">相机名称</param>
        /// <returns>相机配置，未找到返回null</returns>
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

            // 从注册表获取类型
            var configType = GetRegisteredConfigType(typeName);
            if (configType == null)
            {
                LogService.Instance.Error($"[CameraManager] 未注册的配置类型: {typeName}", LogSource);
                return null;
            }

            return GetCameraConfigByType(configType, cameraName);
        }

        /// <summary>
        /// 根据连接类型和相机名称查询配置
        /// </summary>
        /// <param name="connectionType">连接类型</param>
        /// <param name="cameraName">相机名称</param>
        /// <returns>相机配置，未找到返回null</returns>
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
                LogService.Instance.Error($"[CameraManager] 未注册连接类型 {connectionType} 对应的配置类型", LogSource);
                return null;
            }

            return GetCameraConfigByType(configType, cameraName);
        }

        /// <summary>
        /// 根据Type对象动态查询配置（反射方式）
        /// </summary>
        /// <param name="configType">配置类型</param>
        /// <param name="cameraName">相机名称</param>
        /// <returns>相机配置</returns>
        private ICameraConfig? GetCameraConfigByType(Type configType, string cameraName)
        {
            try
            {
                // 使用反射调用泛型方法
                var method = typeof(CameraManager)
                    .GetMethod(nameof(GetCameraConfig), 1, new[] { typeof(string) });

                if (method == null)
                {
                    LogService.Instance.Error("[CameraManager] 未找到泛型查询方法", LogSource);
                    return null;
                }

                var genericMethod = method.MakeGenericMethod(configType);
                return genericMethod.Invoke(this, new object[] { cameraName }) as ICameraConfig;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraManager] 动态查询配置失败: {ex.Message}", LogSource);
                return null;
            }
        }

        /// <summary>
        /// 获取所有类型的相机配置
        /// </summary>
        /// <returns>所有相机配置列表</returns>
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
                    LogService.Instance.Error($"[CameraManager] 查询 {configType.Name} 配置失败: {ex.Message}", LogSource);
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
                var method = typeof(CameraManager)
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
                LogService.Instance.Error($"[CameraManager] 动态查询所有配置失败: {ex.Message}", LogSource);
                return new List<ICameraConfig>();
            }
        }

        #endregion

        #region 数据库保存/更新相机参数（泛型方法）

        /// <summary>
        /// 保存相机配置到数据库（泛型版本）
        /// </summary>
        /// <typeparam name="T">配置类型</typeparam>
        /// <param name="config">相机配置</param>
        /// <returns>是否保存成功</returns>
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
                    if (config.Id > 0)
                {
                    // 更新已有配置
                    result = BaseDBService<T>.Instance?.Context
                        .Updateable(config)
                        .ExecuteCommand() ?? 0;

                    if (result > 0)
                    {
                        LogService.Instance.Info($"[CameraManager] 更新相机配置成功: {config.Name}", LogSource);
                    }
                }
                else
                {
                    // 新增配置
                    result = BaseDBService<T>.Instance?.Context
                        .Insertable(config)
                        .ExecuteReturnIdentity() ?? 0;

                    if (result > 0)
                    {
                        config.Id = result;
                        LogService.Instance.Info($"[CameraManager] 新增相机配置成功: {config.Name}, ID={result}", LogSource);
                    }
                }

                return result > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraManager] 保存相机配置失败: {ex.Message}", LogSource);
                return false;
            }
        }

        /// <summary>
        /// 保存相机配置（自动识别类型）
        /// </summary>
        /// <param name="config">相机配置</param>
        /// <returns>是否保存成功</returns>
        public bool SaveCameraConfig(ICameraConfig config)
        {
            if (config == null)
            {
                LogService.Instance.Error("保存失败：配置不能为空", LogSource);
                return false;
            }

            // 根据实际类型调用对应的保存方法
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
                var method = typeof(CameraManager)
                    .GetMethods()
                    .FirstOrDefault(m => m.Name == nameof(SaveCameraConfig)
                        && m.IsGenericMethod
                        && m.GetParameters().Length == 1);

                if (method == null)
                {
                    LogService.Instance.Error("[CameraManager] 未找到泛型保存方法", LogSource);
                    return false;
                }

                var genericMethod = method.MakeGenericMethod(configType);
                var result = genericMethod.Invoke(this, new object[] { config });
                return result is bool b && b;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraManager] 反射保存配置失败: {ex.Message}", LogSource);
                return false;
            }
        }

        /// <summary>
        /// 批量保存相机配置（泛型版本）
        /// </summary>
        /// <typeparam name="T">配置类型</typeparam>
        /// <param name="configs">相机配置列表</param>
        /// <returns>成功保存的数量</returns>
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

            LogService.Instance.Info($"[CameraManager] 批量保存 {typeof(T).Name} 配置完成: {successCount}/{configs.Count()}", LogSource);
            return successCount;
        }

        /// <summary>
        /// 更新相机配置的指定字段（泛型版本）
        /// </summary>
        /// <typeparam name="T">配置类型</typeparam>
        /// <param name="id">配置ID</param>
        /// <param name="updateAction">更新操作</param>
        /// <returns>是否更新成功</returns>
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
                    LogService.Instance.Warn($"[CameraManager] 未找到要更新的相机配置: ID={id}", LogSource);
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
                LogService.Instance.Error($"[CameraManager] 更新相机配置失败: {ex.Message}", LogSource);
                return false;
            }
        }

        /// <summary>
        /// 更新相机配置的指定列（泛型版本）
        /// </summary>
        /// <typeparam name="T">配置类型</typeparam>
        /// <param name="cameraName">相机名称</param>
        /// <param name="columns">要更新的列表达式</param>
        /// <returns>是否更新成功</returns>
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
                LogService.Instance.Error($"[CameraManager] 更新相机配置列失败: {ex.Message}", LogSource);
                return false;
            }
        }

        #endregion

        #region 数据库删除相机参数（泛型方法）

        /// <summary>
        /// 删除相机配置（泛型版本）
        /// </summary>
        /// <typeparam name="T">配置类型</typeparam>
        /// <param name="id">配置ID</param>
        /// <returns>是否删除成功</returns>
        public bool DeleteCameraConfig<T>(int id) where T : class, ICameraConfig, new()
        {
            if (id <= 0)
            {
                LogService.Instance.Error("删除失败：ID必须大于0", LogSource);
                return false;
            }

            try
            {
                var result = BaseDBService<T>.Instance?.Context
                    .Deleteable<T>()
                    .Where(c => c.Id == id)
                    .ExecuteCommand() ?? 0;

                if (result > 0)
                {
                    LogService.Instance.Info($"[CameraManager] 删除 {typeof(T).Name} 配置成功: ID={id}", LogSource);
                }

                return result > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraManager] 删除相机配置失败: {ex.Message}", LogSource);
                return false;
            }
        }

        /// <summary>
        /// 根据名称删除相机配置（泛型版本）
        /// </summary>
        /// <typeparam name="T">配置类型</typeparam>
        /// <param name="cameraName">相机名称</param>
        /// <returns>是否删除成功</returns>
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
                    LogService.Instance.Info($"[CameraManager] 删除相机配置成功: {cameraName}", LogSource);
                }

                return result > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraManager] 删除相机配置失败: {ex.Message}", LogSource);
                return false;
            }
        }

        /// <summary>
        /// 根据条件删除相机配置（泛型版本）
        /// </summary>
        /// <typeparam name="T">配置类型</typeparam>
        /// <param name="predicate">删除条件</param>
        /// <returns>删除的数量</returns>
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

                LogService.Instance.Info($"[CameraManager] 条件删除 {typeof(T).Name} 配置完成: {result} 条", LogSource);
                return result;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[CameraManager] 条件删除相机配置失败: {ex.Message}", LogSource);
                return 0;
            }
        }

        #endregion

        #region 从数据库加载相机并创建（泛型方法）

        /// <summary>
        /// 从数据库加载指定类型的相机配置并创建相机实例
        /// </summary>
        /// <typeparam name="T">配置类型</typeparam>
        /// <param name="autoConnect">是否自动连接</param>
        /// <returns>成功创建的相机数量</returns>
        public int LoadAndCreateCamerasFromDatabase<T>(bool autoConnect = false) where T : class, ICameraConfig, new()
        {
            var configs = GetAllCameraConfigs<T>();
            if (configs.Count == 0)
            {
                LogService.Instance.Warn($"[CameraManager] 数据库中没有 {typeof(T).Name} 配置", LogSource);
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
                    LogService.Instance.Error($"[CameraManager] 创建相机 {config.Name} 失败: {ex.Message}", LogSource);
                }
            }

            LogService.Instance.Info($"[CameraManager] 从数据库加载并创建 {typeof(T).Name} 相机完成: {successCount}/{configs.Count}", LogSource);
            return successCount;
        }

        /// <summary>
        /// 从数据库加载所有类型的相机配置并创建相机实例
        /// </summary>
        /// <param name="autoConnect">是否自动连接</param>
        /// <returns>成功创建的相机数量</returns>
        public int LoadAndCreateAllCamerasFromDatabase(bool autoConnect = false)
        {
            int totalSuccess = 0;

            // 遍历所有注册的配置类型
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
                            LogService.Instance.Error($"[CameraManager] 创建相机 {config.Name} 失败: {ex.Message}", LogSource);
                        }
                    }
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"[CameraManager] 加载 {configType.Name} 类型相机失败: {ex.Message}", LogSource);
                }
            }

            LogService.Instance.Info($"[CameraManager] 从数据库加载并创建所有相机完成: {totalSuccess}", LogSource);
            return totalSuccess;
        }

        /// <summary>
        /// 从数据库加载指定相机配置并创建相机实例（泛型版本）
        /// </summary>
        /// <typeparam name="T">配置类型</typeparam>
        /// <param name="cameraName">相机名称</param>
        /// <param name="autoConnect">是否自动连接</param>
        /// <returns>创建的相机实例，失败返回null</returns>
        public ICamera? LoadAndCreateCameraFromDatabase<T>(string cameraName, bool autoConnect = false) where T : class, ICameraConfig, new()
        {
            var config = GetCameraConfig<T>(cameraName);
            if (config == null)
            {
                LogService.Instance.Warn($"[CameraManager] 数据库中未找到相机配置: {cameraName}", LogSource);
                return null;
            }

            var camera = CreateCamera(config);
            if (camera != null && autoConnect)
            {
                camera.Connect();
            }

            return camera;
        }

        /// <summary>
        /// 同步相机运行参数到数据库（泛型版本）
        /// </summary>
        /// <typeparam name="T">配置类型</typeparam>
        /// <param name="cameraName">相机名称</param>
        /// <returns>是否同步成功</returns>
        public bool SyncCameraConfigToDatabase<T>(string cameraName) where T : class, ICameraConfig, new()
        {
            if (!_cameras.TryGetValue(cameraName, out var camera))
            {
                LogService.Instance.Warn($"[CameraManager] 未找到运行中的相机: {cameraName}", LogSource);
                return false;
            }

            if (camera.Config is T typedConfig)
            {
                return SaveCameraConfig(typedConfig);
            }

            LogService.Instance.Error($"[CameraManager] 相机配置类型不匹配: 期望 {typeof(T).Name}", LogSource);
            return false;
        }

        /// <summary>
        /// 同步所有相机运行参数到数据库
        /// </summary>
        /// <returns>成功同步的数量</returns>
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

            LogService.Instance.Info($"[CameraManager] 同步所有相机配置到数据库完成: {successCount}/{_cameras.Count}", LogSource);
            return successCount;
        }

        #endregion
    }
}