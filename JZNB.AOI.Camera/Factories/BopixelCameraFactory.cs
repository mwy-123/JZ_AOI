using JZNB.AOI.Camera.Abstractions;
using JZNB.AOI.Camera.Cameras.FrameGrabber;
using JZNB.AOI.Camera.Models;
using JZNB.AOI.Camera.Parameters;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Camera.Factories
{
    /// <summary>
    /// Bopixel 相机工厂
    /// </summary>
    public class BopixelCameraFactory : ICameraFactory, IDisposable
    {
        private readonly List<BopixelCamera> _createdCameras = new();
        private bool _disposed;

        public ConnectionType ConnectionType => ConnectionType.FrameGrabber;

        /// <summary>
        /// 工厂名称
        /// </summary>
        public string FactoryName => "Bopixel";

        public BopixelCameraFactory()
        {
            // 确保SDK初始化
            BopixelSdkManager.Instance.EnsureInitialized();
        }


        /// <summary>
        /// 枚举所有可用设备
        /// </summary>
        public IReadOnlyList<ICameraConfig> EnumerateDevices()
        {
            var devices = new List<ICameraConfig>();

            if (!BopixelSdkManager.Instance.IsInitialized)
            {
                LogService.Instance.Warn("[BopixelFactory] SDK未初始化", "Bopixel");
                return devices;
            }

            // 枚举所有采集卡
            for (uint cardIndex = 0; cardIndex < BopixelSdkManager.MaxCardCount; cardIndex++)
            {
                if (!BopixelSdkManager.Instance.GetCardInfo(cardIndex, out var cardInfo))
                    continue;

                if (cardInfo.IsAvailable == 0)
                    continue;

                LogService.Instance.Info($"[BopixelFactory] 发现采集卡 {cardIndex}: {cardInfo.if_display_name}", "Bopixel");

                // 枚举该卡上的所有相机
                for (uint cameraIndex = 0; cameraIndex < BopixelSdkManager.MaxCameraPerCard; cameraIndex++)
                {
                    if (!BopixelSdkManager.Instance.GetDeviceInfo(cardIndex, cameraIndex, out var devInfo))
                        continue;

                    if (devInfo.IsAvailable == 0)
                        continue;

                    var config = new BopixelCameraConfig
                    {
                        Name = $"Bopixel_Card{cardIndex}_Cam{cameraIndex}",
                        DeviceId = devInfo.DeviceID,
                        VendorName = devInfo.DeviceVendorName,
                        ModelName = devInfo.DeviceModelName,
                        SerialNumber = devInfo.DeviceSerialNumber,
                        DeviceVersion = devInfo.DeviceVersion,
                        DisplayName = devInfo.DeviceDisplayName,
                        ConnectionType = ConnectionType.FrameGrabber,
                        TransportLayerType = devInfo.TlType,
                        CardIndex = cardIndex,
                        CameraIndex = cameraIndex,
                        IsAvailable = true,
                        AccessStatus = devInfo.AccessStatus
                    };

                    devices.Add(config);
                    LogService.Instance.Info($"[BopixelFactory]   发现相机 {cameraIndex}: {config.ModelName} ({config.SerialNumber})", "Bopixel");
                }
            }

            return devices;
        }

        /// <summary>
        /// 根据配置创建相机
        /// </summary>
        public ICamera CreateCamera(ICameraConfig info)
        {
            if (info is not BopixelCameraConfig bopixelConfig)
            {
                bopixelConfig = new BopixelCameraConfig
                {
                    Name = info.Name,
                    CardIndex = info.CardIndex,
                    CameraIndex = info.CameraIndex,
                    ConnectionType = ConnectionType.FrameGrabber
                };
            }

            return CreateBopixelCamera(bopixelConfig);
        }

        /// <summary>
        /// 根据索引创建相机
        /// </summary>
        public ICamera CreateCamera(uint cardIndex, uint cameraIndex)
        {
            var config = new BopixelCameraConfig
            {
                Name = $"Bopixel_Card{cardIndex}_Cam{cameraIndex}",
                CardIndex = cardIndex,
                CameraIndex = cameraIndex,
                ConnectionType = ConnectionType.FrameGrabber,
                IsAvailable = true
            };

            return CreateBopixelCamera(config);
        }

        /// <summary>
        /// 创建 Bopixel 相机（内部方法）
        /// </summary>
        private BopixelCamera CreateBopixelCamera(BopixelCameraConfig config)
        {
            var adapter = new BopixelAdapter(config.CardIndex, config.CameraIndex);
            var camera = new BopixelCamera(adapter, config);

            _createdCameras.Add(camera);
            LogService.Instance.Info($"[BopixelFactory] 创建相机: {camera.Id}", "Bopixel");

            return camera;
        }

        /// <summary>
        /// 批量创建指定采集卡上的所有相机
        /// </summary>
        public List<BopixelCamera> CreateAllCamerasOnCard(uint cardIndex, uint cameraCount = 4)
        {
            var cameras = new List<BopixelCamera>();

            for (uint i = 0; i < cameraCount; i++)
            {
                try
                {
                    var camera = (BopixelCamera)CreateCamera(cardIndex, i);
                    cameras.Add(camera);
                }
                catch (Exception ex)
                {
                    LogService.Instance.Warn($"[BopixelFactory] 创建相机 Card{cardIndex}_Cam{i} 失败: {ex.Message}", "Bopixel");
                }
            }

            return cameras;
        }

        /// <summary>
        /// 初始化SDK日志
        /// </summary>
        public bool InitializeLog(string logFolder, Bopixel.scap_log_level logLevel = Bopixel.scap_log_level.scap_info)
        {
            return BopixelSdkManager.Instance.InitializeLog(logFolder, logLevel);
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (_disposed) return;

            if (disposing)
            {
                // 释放所有创建的相机
                foreach (var camera in _createdCameras)
                {
                    try
                    {
                        camera.Dispose();
                    }
                    catch { }
                }
                _createdCameras.Clear();
            }

            _disposed = true;
        }

        ~BopixelCameraFactory()
        {
            Dispose(false);
        }
    }
}
