using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Light;
using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace JZNB.AOI.Globals.Light
{
    /// <summary>
    /// 光源控制基类 - 提供通用实现
    /// </summary>
    public abstract class LightControlBase : ObservableObject, ILightControl
    {
        #region 私有字段

        protected SocketClientHelper? _client;
        protected CancellationTokenSource _cts = new();
        protected BlockingCollection<byte[]> _messageQueue = new();
        protected LightControlInfo _lightControlInfo = new();
        protected readonly object _statusLock = new();
        protected bool _disposed = false;

        #endregion

        #region 属性实现

        public LightInfo LightInfo { get; set; }

        public LightControlInfo LightControlInfo
        {
            get => _lightControlInfo;
            set
            {
                _lightControlInfo = value ?? new LightControlInfo();
                OnStatusChanged?.Invoke(_lightControlInfo);
                OnPropertyChanged();
            }
        }

        public bool IsConnected => _client?.IsConnected ?? false;

        public virtual int CurrentIntensity
        {
            get
            { 
                GetIntensity();
                return _lightControlInfo.Intensity;
            }
            set
            {
                if (_lightControlInfo.Intensity != value)
                {
                    _lightControlInfo.Intensity = value;
                    //SetIntensity(value);
                }
                OnPropertyChanged();
            }
        }

        public virtual bool CurrentIsOn
        {
            get => _lightControlInfo.IsOn;
            set
            {
                if (_lightControlInfo.IsOn != value)
                {
                    _lightControlInfo.IsOn = value;
                    SetSwitch(value);
                }
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// 光源品牌 - 子类必须实现
        /// </summary>
        public abstract LightBrand Brand { get; }

        /// <summary>
        /// 模块名称
        /// </summary>
        protected virtual string ModuleName => $"{Brand}Light";

        #endregion

        #region 事件

        public event Action? OnConnected;
        public event Action? OnDisconnected;
        public event Action<LightControlInfo>? OnStatusChanged;
        public event Action<int>? OnIntensityChanged;

        /// <summary>
        /// 状态回调委托（兼容旧代码）
        /// </summary>
        public Action<LightControlInfo>? HandleLightStatus { get; set; }

        #endregion

        #region 构造函数

        protected LightControlBase(LightInfo lightInfo)
        {
            LightInfo = lightInfo ?? throw new ArgumentNullException(nameof(lightInfo));
        }

        protected LightControlBase(LightInfo lightInfo, LightControlInfo controlInfo)
            : this(lightInfo)
        {
            _lightControlInfo = controlInfo ?? new LightControlInfo();
        }

        #endregion

        #region 连接控制

        public virtual void Connect()
        {
            if (!LightInfo.Enable)
            {
                LogService.Instance.Warn($"{ModuleName} 光源未启用", ModuleName);
                return;
            }

            Connect(LightInfo.TcpIpAddress, LightInfo.TcpPort);
        }

        protected virtual void Connect(string ip, int port)
        {
            try
            {
                if (_client?.IsConnected == true)
                {
                    _client.Close();
                }

                if (_cts.IsCancellationRequested)
                {
                    _cts.Dispose();
                    _cts = new CancellationTokenSource();
                }

                _client = new SocketClientHelper(ip, port);
                _client.HandleClientClose = HandleClientClose;
                _client.HandleClientConnected = HandleClientConnected;
                _client.HandleReceiveMessage = HandleReceiveMessage;
                _client.Connect();

                StartMessageProcessing();

                LogService.Instance.Info($"{ModuleName} 开始连接 {ip}:{port}", ModuleName);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"Connect 异常: {ex}", ModuleName);
            }
        }

        public virtual void Disconnect()
        {
            try
            {
                _cts.Cancel();
                _client?.Close();
                LogService.Instance.Info($"{ModuleName} 已断开连接", ModuleName);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"Disconnect 异常: {ex}", ModuleName);
            }
        }

        #endregion

        #region 抽象方法 - 子类必须实现

        public abstract void SetIntensity(int intensity);
        public abstract int GetIntensity();
        public abstract void SetSwitch(bool isOn);
        public abstract bool GetSwitch();
        protected abstract void ProcessMessage(byte[] message);

        #endregion

        #region 通用方法

        public virtual void TurnOn() => SetSwitch(true);
        public virtual void TurnOff() => SetSwitch(false);

        public virtual void RefreshStatus()
        {
            if (!LightInfo.Enable || !IsConnected) return;

            GetIntensity();
            Thread.Sleep(200);
            GetSwitch();
        }

        public virtual void ApplySettings()
        {
            if (!LightInfo.Enable) return;

            lock (_statusLock)
            {
                SetIntensity(_lightControlInfo.Intensity);
                Thread.Sleep(150);
                SetSwitch(_lightControlInfo.IsOn);
            }

            LogService.Instance.Info($"{ModuleName} 设置已应用", ModuleName);
        }

        /// <summary>
        /// 获取连接信息字符串
        /// </summary>
        public virtual string GetConnectionInfo()
        {
            return $"{LightInfo.TcpIpAddress}:{LightInfo.TcpPort} (SlaveId:{LightInfo.SlaveId}, Channel:{LightInfo.ChannelNum})";
        }

        /// <summary>
        /// 获取状态摘要
        /// </summary>
        public virtual string GetStatusSummary()
        {
            lock (_statusLock)
            {
                return $"亮度:{_lightControlInfo.Intensity}, 开关:{(_lightControlInfo.IsOn ? "开" : "关")}";
            }
        }

        #endregion

        #region 消息处理

        private void StartMessageProcessing()
        {
            Task.Run(() =>
            {
                while (!_cts.IsCancellationRequested)
                {
                    try
                    {
                        foreach (var message in _messageQueue.GetConsumingEnumerable(_cts.Token))
                        {
                            ProcessMessage(message);
                            Thread.Sleep(100);
                        }
                    }
                    catch (OperationCanceledException) { break; }
                    catch (Exception ex)
                    {
                        LogService.Instance.Error($"消息处理异常: {ex}", ModuleName);
                    }
                }
            }, _cts.Token);
        }

        protected virtual void HandleClientConnected(SocketClientHelper helper)
        {
            LogService.Instance.Info($"{ModuleName} 连接成功", ModuleName);
            OnConnected?.Invoke();

            Task.Run(() =>
            {
                Thread.Sleep(500);
                RefreshStatus();
            });
        }

        protected virtual void HandleClientClose(SocketClientHelper helper)
        {
            LogService.Instance.Info($"{ModuleName} 连接断开", ModuleName);
            OnDisconnected?.Invoke();
        }

        protected virtual void HandleReceiveMessage(byte[] data, SocketClientHelper helper)
        {
            try
            {
                _messageQueue.Add(data);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"接收消息异常: {ex}", ModuleName);
            }
        }

        protected bool SendBytes(byte[] data)
        {
            if (!EnsureConnected()) return false;

            try
            {
                _client!.SendBytes(data);
                LogService.Instance.Debug($"发送: {BitConverter.ToString(data)}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"发送失败: {ex}", ModuleName);
                return false;
            }
        }

        protected bool SendString(string data)
        {
            if (!EnsureConnected()) return false;

            try
            {
                _client!.SendString(data);
                LogService.Instance.Debug($"发送: {data}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"发送失败: {ex}", ModuleName);
                return false;
            }
        }

        private bool EnsureConnected()
        {
            if (IsConnected) return true;

            for (int i = 0; i < 3; i++)
            {
                LogService.Instance.Warn($"尝试重连 ({i + 1}/3)", ModuleName);
                _client?.Connect();
                Thread.Sleep(1000);
                if (IsConnected) return true;
            }

            LogService.Instance.Error("无法建立连接", ModuleName);
            return false;
        }

        /// <summary>
        /// 触发状态变化通知
        /// </summary>
        protected void RaiseStatusChanged()
        {
            OnStatusChanged?.Invoke(_lightControlInfo);
            HandleLightStatus?.Invoke(_lightControlInfo); 
        }

        /// <summary>
        /// 触发亮度变化通知
        /// </summary>
        protected void RaiseIntensityChanged(int intensity)
        {
            OnIntensityChanged?.Invoke(intensity);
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
                if (IsConnected && _lightControlInfo.IsOn)
                {
                    TurnOff();
                    Thread.Sleep(100);
                }

                Disconnect();
                _cts?.Dispose();
                _messageQueue?.Dispose();
            }

            _disposed = true;
        }

        ~LightControlBase() => Dispose(false);

        #endregion
    }
}