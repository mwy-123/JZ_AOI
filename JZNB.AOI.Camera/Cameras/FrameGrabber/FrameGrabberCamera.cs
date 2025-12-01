using JZNB.AOI.Camera.Abstractions;
using JZNB.AOI.Camera.Events;
using JZNB.AOI.Camera.Models;
using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Camera.Cameras.FrameGrabber
{
    public class FrameGrabberCamera : ICamera
    {
        #region 私有字段

        protected ICameraAdapter _adapter;
        protected ICameraConfig _config;
        protected CameraStatus _status = CameraStatus.Disconnected;
        protected bool _disposed;
        protected readonly object _lockObject = new();

        #endregion

        #region 属性

        public ICameraConfig Config
        {
            get => _config;
            set => _config = value;
        }

        public ICameraAdapter Adapter
        {
            get => _adapter;
            set => _adapter = value;
        }

        public CameraStatus Status
        {
            get => _status;
            set
            {
                if (_status != value)
                {
                    var oldStatus = _status;
                    _status = value;
                    OnStatusChanged(oldStatus, value);
                }
            }
        }

        public bool IsConnected
        {
            get => _status == CameraStatus.Connected || _status == CameraStatus.Grabbing;
            set { }
        }

        public bool IsGrabbing
        {
            get => _status == CameraStatus.Grabbing;
            set { }
        }

        /// <summary>
        /// 相机唯一标识
        /// </summary>
        public string Id => _config?.Name ?? "Unknown";

        /// <summary>
        /// 相机名称
        /// </summary>
        public string Name
        {
            get => _config?.Name ?? "Unknown";
            set
            {
                if (_config != null)
                    _config.Name = value;
            }
        }

        #endregion

        #region 事件

        public event EventHandler<FrameData>? FrameArrived;
        public event EventHandler<CameraStatus>? StatusChanged;
        public event EventHandler<CameraErrorEvents>? ErrorOccurred;

        #endregion

        #region 构造函数

        /// <summary>
        /// 带参数构造函数
        /// </summary>
        public FrameGrabberCamera(ICameraAdapter adapter, ICameraConfig config)
        {
            _adapter = adapter ?? throw new ArgumentNullException(nameof(adapter));
            _config = config ?? throw new ArgumentNullException(nameof(config));
        }

        /// <summary>
        /// 受保护的无参构造函数（供子类使用）
        /// </summary>
        protected FrameGrabberCamera()
        {
            _adapter = null!;
            _config = null!;
        }

        #endregion

        #region 连接控制

        public virtual bool Connect()
        {
            lock (_lockObject)
            {
                if (IsConnected) return true;

                try
                {
                    Status = CameraStatus.Connecting;

                    if (!_adapter.Open())
                    {
                        OnError(-1, $"打开设备失败: {_adapter.GetLastError()}");
                        Status = CameraStatus.Error;
                        return false;
                    }

                    Status = CameraStatus.Connected;
                    return true;
                }
                catch (Exception ex)
                {
                    OnError(-1, $"连接异常: {ex.Message}");
                    Status = CameraStatus.Error;
                    return false;
                }
            }
        }

        public virtual bool Disconnect()
        {
            lock (_lockObject)
            {
                if (!IsConnected) return true;

                try
                {
                    if (IsGrabbing)
                    {
                        StopGrabbing();
                    }

                    if (!_adapter.Close())
                    {
                        OnError(-1, $"关闭设备失败: {_adapter.GetLastError()}");
                        return false;
                    }

                    Status = CameraStatus.Disconnected;
                    return true;
                }
                catch (Exception ex)
                {
                    OnError(-1, $"断开连接异常: {ex.Message}");
                    return false;
                }
            }
        }

        #endregion

        #region 采集控制

        public virtual bool StartGrabbing()
        {
            lock (_lockObject)
            {
                if (!IsConnected)
                {
                    OnError(-1, "相机未连接");
                    return false;
                }

                if (IsGrabbing) return true;

                try
                {
                    if (!_adapter.StartCapture(32, OnFrameArrived))
                    {
                        OnError(-1, $"启动采集失败: {_adapter.GetLastError()}");
                        return false;
                    }

                    Status = CameraStatus.Grabbing;
                    return true;
                }
                catch (Exception ex)
                {
                    OnError(-1, $"启动采集异常: {ex.Message}");
                    return false;
                }
            }
        }

        public virtual bool StopGrabbing()
        {
            lock (_lockObject)
            {
                if (!IsGrabbing) return true;

                try
                {
                    if (!_adapter.StopCapture())
                    {
                        OnError(-1, $"停止采集失败: {_adapter.GetLastError()}");
                        return false;
                    }

                    Status = CameraStatus.Connected;
                    return true;
                }
                catch (Exception ex)
                {
                    OnError(-1, $"停止采集异常: {ex.Message}");
                    return false;
                }
            }
        }

        public virtual bool TriggerOnce()
        {
            if (!IsGrabbing)
            {
                OnError(-1, "相机未在采集中");
                return false;
            }

            return _adapter.SoftwareTrigger();
        }

        #endregion

        #region 事件处理

        protected virtual void OnFrameArrived(FrameData frame)
        {
            frame.CameraId = Id;
            FrameArrived?.Invoke(this, frame);
        }

        protected virtual void OnStatusChanged(CameraStatus oldStatus, CameraStatus newStatus)
        {
            StatusChanged?.Invoke(this, newStatus);
        }

        protected virtual void OnError(int errorCode, string errorMessage)
        {
            ErrorOccurred?.Invoke(this, new CameraErrorEvents(Id, errorCode, errorMessage));
        }

        #endregion

        #region Dispose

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
                Disconnect();
                _adapter?.Dispose();
            }

            _disposed = true;
        }

        ~FrameGrabberCamera()
        {
            Dispose(false);
        }

        #endregion
    }
}
