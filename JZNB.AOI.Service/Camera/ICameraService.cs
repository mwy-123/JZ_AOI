using JZNB.AOI.Common;
using JZNB.AOI.Globals.Camera;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Globals.Camera.Bopixels;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.Service.Light;
using JZNB.AOI.Service.Turret;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.Camera
{
    /// <summary>
    /// 相机服务接口
    /// 定义相机管理的所有功能
    /// </summary>
    public interface ICameraService : IDisposable
    {
        #region 属性

        /// <summary>
        /// 所有已注册的相机
        /// </summary>
        IReadOnlyDictionary<string, ICamera> Cameras { get; }

        /// <summary>
        /// 相机数量
        /// </summary>
        int CameraCount { get; }

        /// <summary>
        /// 已注册的工厂名称列表
        /// </summary>
        IReadOnlyCollection<string> RegisteredFactories { get; }

        /// <summary>
        /// 是否已初始化
        /// </summary>
        bool IsInitialized { get; }

        /// <summary>
        /// 日志源标识
        /// </summary>
        string LogSource { get; }

        /// <summary>
        /// 已连接的相机数量
        /// </summary>
        int ConnectedCount { get; }

        /// <summary>
        /// 正在采集的相机数量
        /// </summary>
        int GrabbingCount { get; }

        /// <summary>
        /// 检查所有相机是否都已连接
        /// </summary>
        bool AllConnected { get; }

        /// <summary>
        /// 检查所有相机是否都在采集
        /// </summary>
        bool AllGrabbing { get; }

        /// <summary>
        /// 获取所有已注册的配置类型名称
        /// </summary>
        IReadOnlyCollection<string> RegisteredConfigTypes { get; }

        #endregion

        #region 事件

        /// <summary>
        /// 相机添加事件
        /// </summary>
        event EventHandler<ICamera>? CameraAdded;

        /// <summary>
        /// 相机移除事件
        /// </summary>
        event EventHandler<string>? CameraRemoved;

        /// <summary>
        /// 设备枚举完成事件
        /// </summary>
        event EventHandler<IReadOnlyList<ICameraConfig>>? DevicesEnumerated;

        /// <summary>
        /// 全局帧到达事件（任意相机的帧）
        /// </summary>
        event EventHandler<FrameGrabbedEventArgs>? GlobalFrameArrived;

        /// <summary>
        /// 全局错误事件
        /// </summary>
        event EventHandler<CameraErrorEvents>? GlobalErrorOccurred;

        /// <summary>
        /// 相机状态变化事件
        /// </summary>
        event EventHandler<CameraStatusChangedEventArgs>? CameraStatusChanged;

        #endregion

        #region 初始化方法

        /// <summary>
        /// 初始化创建相机实例
        /// </summary>
        void InitCamera();

        #endregion

        #region 工厂管理

        void RegisterFactory(string name, ICameraFactory factory);
        void UnregisterFactory(string name);
        ICameraFactory? GetFactory(string name);
        TFactory? GetFactory<TFactory>() where TFactory : class, ICameraFactory;
        BopixelCameraFactory? GetBopixelFactory();
        ICameraFactory? GetFactoryByConnectionType(ConnectionType connectionType);

        #endregion

        #region 相机创建

        ICamera? CreateCamera(ICameraConfig config);
        BopixelCamera? CreateBopixelCamera(uint cardIndex, uint cameraIndex, string? name = null);
        List<BopixelCamera> CreateAllBopixelCamerasOnCard(uint cardIndex, uint cameraCount = 4);
        List<BopixelCamera> CreateAllBopixelCameras(uint cardCount, uint camerasPerCard = 4);
        void RegisterExternalCamera(ICamera camera);

        #endregion

        #region 相机获取

        ICamera? GetCamera(CameraType cameraType);

        ICamera? GetCamera(string name);
        T? GetCamera<T>(string name) where T : class, ICamera;

        T? GetCamera<T>(CameraType cameraType) where T : class, ICamera;
        BopixelCamera? GetBopixelCamera(uint cardIndex, uint cameraIndex);
        List<ICamera> GetAllCameras();
        List<T> GetCameras<T>() where T : class, ICamera;
        List<BopixelCamera> GetCamerasOnCard(uint cardIndex);
        bool ContainsCamera(string name);

        /// <summary>
        /// 通过枚举查看是否存在指定类型的相机
        /// </summary>
        /// <param name="cameraType"></param>
        /// <returns></returns>
        bool ContainsCamera(CameraType cameraType);
        List<string> GetCameraKeys();

        #endregion

        #region 
        /// <summary>
        /// 检测字典中是否存在 指定 Key 值的相机
        /// </summary>
        /// <param name="key"></param>
        /// <returns></returns>
        public bool CheckCameraDictionaryExist(string key);
        #endregion

        #region 相机移除

        bool RemoveCamera(string name, bool dispose = true);
        void RemoveAllCameras(bool dispose = true);
        void RemoveCamerasOnCard(uint cardIndex, bool dispose = true);

        #endregion

        #region 批量操作

        int ConnectAll();
        Task<int> ConnectAllAsync(CancellationToken cancellationToken = default);
        int DisconnectAll();
        int StartGrabbingAll();
        int StopGrabbingAll();
        int TriggerAll();
        int Trigger(params string[] cameraNames);
        int TriggerCamerasOnCard(uint cardIndex);
        void ForEach(Action<ICamera> action);
        void ForEach<T>(Action<T> action) where T : class, ICamera;
        int ExecuteOnCameras(IEnumerable<string> cameraNames, Func<ICamera, bool> action);

        #endregion

        #region 状态查询

        IReadOnlyList<ICamera> GetConnectedCameras();
        IReadOnlyList<ICamera> GetGrabbingCameras();
        IReadOnlyList<ICamera> GetCamerasByStatus(CameraStatus status);
        Dictionary<CameraStatus, int> GetStatusStatistics();

        #endregion

        #region 镜头相关操作

        /// <summary>
        // 1. 根据相机key值取图
        /// </summary>
        /// <param name="cameraKey">相机唯一标识</param>
        /// <returns>FrameData (图像帧数据</returns>
        FrameData GetImageByCameraKey(string cameraKey);


        /// <summary>
        /// 根据相机key值获取镜头信息（返回镜头list）
        /// </summary>
        /// <param name="cameraKey">相机唯一标识</param>
        /// <returns>List<LensConfig> (镜头配置列表</returns>
        List<LensConfig> GetLensListByCameraKey(string cameraKey);

        /// <summary>
        /// 根据相机key值和镜头key值获取相机的偏移量/镜头的偏移量
        /// </summary>
        /// <param name="cameraKey">相机唯一标识</param>
        /// <param name="lensKey">镜头唯一标识</param>
        /// <returns>CamLensOffsetInfo</returns>
        CamLensOffsetInfo GetOffsetByCameraAndLens(string cameraKey, string lensKey);

        Position3D GetCameraLensOffset(string cameraKey, string lensKey, string targetCameraKey, string targetLensKey);

        /// <summary>
        /// 根据相机Key值和镜头Key值获取图像像素对应机械坐标的关系（像素当量）
        /// </summary>
        /// <param name="cameraKey">相机唯一标识</param>
        /// <param name="lensKey">镜头唯一标识</param>
        /// <returns>double (像素当量值，单位如 mm/pixel</returns>
        (double X, double Y) GetPixelEquivalentByCameraAndLens(string cameraKey, string lensKey);


       Position2D GetPixelEquivalentByCameraAndLens(CameraType cameraKey, Magnification lensKey);

        /// <summary>
        /// 根据相机Key值和镜头Key值切换到该镜头
        /// </summary>
        /// <param name="cameraKey">相机唯一标识</param>
        /// <param name="lensKey">镜头唯一标识</param>
        /// <returns>切换是否成功</returns>
        bool SwitchToLens(string cameraKey, string lensKey);

        (double Width, double Height) GetCameraImageSize(CameraType cameraType);
        #endregion

        #region Bopixel 特定操作

        void ConfigureAllBopixelSoftwareTrigger(double framePeriodUs = 10000, double exposurePulseUs = 1000);
        void ConfigureAllBopixelFreeRun();
        void ConfigureAllBopixelHardwareTrigger(string inputPort = "IIN11", long pulseNumber = 1);
        void SetAllBopixelExposure(double exposureUs);
        void SetAllBopixelGain(double gain);

        #endregion

        #region 配置管理

        void SaveAllConfigs(string configFolder);
        void LoadAllConfigs(string configFolder);

        #endregion

        #region 配置类型注册

        void RegisterConfigType<T>(string? typeName = null) where T : class, ICameraConfig, new();
        void RegisterConfigType<T>(ConnectionType connectionType) where T : class, ICameraConfig, new();
        Type? GetRegisteredConfigType(string typeName);
        Type? GetRegisteredConfigType(ConnectionType connectionType);

        #endregion

        #region 数据库查询相机参数

        T? GetCameraConfig<T>(string cameraName) where T : class, ICameraConfig, new();
        List<T>? GetCameraConfig<T>() where T : class, ICameraConfig, new();
        T? GetCameraConfigById<T>(int id) where T : class, ICameraConfig, new();
        List<T> GetAllCameraConfigs<T>() where T : class, ICameraConfig, new();
        bool IsCameraConfigExists<T>(string cameraName) where T : class, ICameraConfig, new();
        ICameraConfig? GetCameraConfig(string typeName, string cameraName);
        ICameraConfig? GetCameraConfig(ConnectionType connectionType, string cameraName);
        List<ICameraConfig> GetAllCameraConfigsAllTypes();

        #endregion

        #region 数据库保存/更新相机参数

        bool SaveCameraConfig<T>(T config) where T : class, ICameraConfig, new();
        bool SaveCameraConfig(ICameraConfig config);
        int SaveCameraConfigs<T>(IEnumerable<T> configs) where T : class, ICameraConfig, new();
        bool UpdateCameraConfig<T>(int id, Action<T> updateAction) where T : class, ICameraConfig, new();
        bool UpdateCameraConfigColumns<T>(string cameraName, Expression<Func<T, T>> columns) where T : class, ICameraConfig, new();

        #endregion

        #region 数据库删除相机参数

        bool DeleteCameraConfig<T>(string name) where T : class, ICameraConfig, new();
        bool DeleteCameraConfigByName<T>(string cameraName) where T : class, ICameraConfig, new();
        int DeleteCameraConfigs<T>(Expression<Func<T, bool>> predicate) where T : class, ICameraConfig, new();

        #endregion

        #region 从数据库加载相机并创建

        int LoadAndCreateCamerasFromDatabase<T>(bool autoConnect = false) where T : class, ICameraConfig, new();
        int LoadAndCreateAllCamerasFromDatabase(bool autoConnect = false);
        ICamera? LoadAndCreateCameraFromDatabase<T>(string cameraName, bool autoConnect = false) where T : class, ICameraConfig, new();
        bool SyncCameraConfigToDatabase<T>(string cameraName) where T : class, ICameraConfig, new();
        int SyncAllCameraConfigsToDatabase();

        #endregion
    }
}