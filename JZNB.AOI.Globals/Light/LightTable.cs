using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Light;
using System;
using System.Collections.Concurrent;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace JZNB.AOI.Globals.Light
{
    /// <summary>
    /// 光源控制对象 - 包含光源配置信息和控制功能
    /// </summary>
    public class LightTable : ObservableObject,ILightControl, IDisposable
    {
        #region 私有字段

        /// <summary>
        /// 当前功能码
        /// </summary>
        private ushort _curFunctionCode = 0x0000;

        /// <summary>
        /// Socket客户端
        /// </summary>
        private SocketClientHelper? _client;

        /// <summary>
        /// 取消令牌源
        /// </summary>
        private CancellationTokenSource _cts = new CancellationTokenSource();

        /// <summary>
        /// 消息队列
        /// </summary>
        private BlockingCollection<byte[]> _messageList = new BlockingCollection<byte[]>();

        /// <summary>
        /// 资源释放标志
        /// </summary>
        private bool _disposed = false;

        /// <summary>
        /// 光源控制状态信息（私有字段）
        /// </summary>
        private LightControlInfo _lightControlInfo;

        /// <summary>
        /// 状态同步锁
        /// </summary>
        private readonly object _statusLock = new object();

        #endregion

        #region 公共属性

        /// <summary>
        /// 光源配置信息
        /// </summary>
        public LightInfo LightInfo { get; set; }

        /// <summary>
        /// 光源控制状态信息（属性 - 大驼峰命名）
        /// </summary>
        public LightControlInfo LightControlInfo
        {
            get { return _lightControlInfo; }
            set
            {
                _lightControlInfo = value ?? new LightControlInfo();
                OnStatusChanged?.Invoke(_lightControlInfo);
            }
        }

        /// <summary>
        /// 模块名称（用于日志记录）
        /// </summary>
        public string ModuleName { get; set; }

        /// <summary>
        /// 是否连接
        /// </summary>
        public bool IsConnected
        {
            get { return _client?.IsConnected ?? false; }
        }

        /// <summary>
        /// 当前亮度值
        /// 使用Set 属性可以 设置亮度并同步到光源
        /// </summary>
        public int CurrentIntensity
        {
            get { return _lightControlInfo.Intensity; }
            set { UpdateIntensity(value); }
        }

        /// <summary>
        /// 当前开关状态（快捷访问）
        /// 使用Set 属性可以 设置亮度并同步到光源
        /// </summary>
        public bool CurrentIsOn
        {
            get { return _lightControlInfo.IsOn; }
            set { UpdateSwitchState(value); }
        }

        /// <summary>
        /// 当前触发模式（快捷访问）
        /// 使用Set 属性可以 设置亮度并同步到光源
        /// </summary>
        public bool CurrentIsNcMode
        {
            get { return _lightControlInfo.IsInNcMode; }
            set { UpdateTriggerMode(value); }
        }

        #endregion

        #region 事件委托

        /// <summary>
        /// 委托/回调函数：当获取到光源状态时，调用这个函数通知外部
        /// </summary>
        public Action<LightControlInfo>? HandleLightStatus;

        /// <summary>
        /// 连接成功事件
        /// </summary>
        public Action? OnConnected;

        /// <summary>
        /// 断开连接事件
        /// </summary>
        public Action? OnDisconnected;

        /// <summary>
        /// 状态变化事件
        /// </summary>
        public Action<LightControlInfo>? OnStatusChanged;

        /// <summary>
        /// 亮度变化事件
        /// </summary>
        public Action<int>? OnIntensityChanged;

        /// <summary>
        /// 开关状态变化事件
        /// </summary>
        public Action<bool>? OnSwitchChanged;

        /// <summary>
        /// 触发模式变化事件
        /// </summary>
        public Action<bool>? OnTriggerModeChanged;

        #endregion

        #region 构造函数

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="lightInfo">光源配置信息</param>
        public LightTable(LightInfo lightInfo)
        {
            LightInfo = lightInfo ?? throw new ArgumentNullException(nameof(lightInfo));
            ModuleName = $"{lightInfo.CameraType}Light";
            _lightControlInfo = new LightControlInfo();
        }

        /// <summary>
        /// 构造函数（带初始状态）
        /// </summary>
        /// <param name="lightInfo">光源配置信息</param>
        /// <param name="lightControlInfo">初始光源控制状态</param>
        public LightTable(LightInfo lightInfo, LightControlInfo lightControlInfo)
        {
            LightInfo = lightInfo ?? throw new ArgumentNullException(nameof(lightInfo));
            _lightControlInfo = lightControlInfo ?? new LightControlInfo();
            ModuleName = $"{lightInfo.CameraType}Light";
        }

        #endregion

        #region 连接管理

        /// <summary>
        /// 使用LightInfo中的配置进行连接
        /// </summary>
        public void Connect()
        {
            if (LightInfo != null && LightInfo.Enable)
            {
                Connect(LightInfo.TcpIpAddress, LightInfo.TcpPort);
            }
            else
            {
                LogService.Instance.Error($"{ModuleName} 光源未启用或配置为空", ModuleName);
            }
        }

        /// <summary>
        /// 连接光源控制器
        /// </summary>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口号</param>
        public void Connect(string ip, int port)
        {
            try
            {
                // 如果已经连接，先断开
                if (_client != null && _client.IsConnected)
                {
                    _client.Close();
                }

                // 重新创建取消令牌
                if (_cts.IsCancellationRequested)
                {
                    _cts.Dispose();
                    _cts = new CancellationTokenSource();
                }

                _client = new SocketClientHelper(ip, port);
                _client.HandleClientClose = new Action<SocketClientHelper>(HandleClientClose);
                _client.HandleClientConnected = new Action<SocketClientHelper>(HandleClientConnected);
                _client.HandleReceiveMessage = new Action<byte[], SocketClientHelper>(HandleReceiveMessage);
                _client.Connect();

                // 启动消息处理任务
                StartMessageProcessingTask();

                LogService.Instance.Info($"{ModuleName} 开始连接 {ip}:{port}", ModuleName);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
        }

        /// <summary>
        /// 启动消息处理任务
        /// </summary>
        private void StartMessageProcessingTask()
        {
            Task.Run(() =>
            {
                while (!_cts.IsCancellationRequested)
                {
                    try
                    {
                        foreach (var message in _messageList.GetConsumingEnumerable(_cts.Token))
                        {
                            try
                            {
                                HandleMessage(message);
                                Thread.Sleep(100);
                            }
                            catch (Exception ex)
                            {
                                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                            }
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                }
            }, _cts.Token);
        }

        /// <summary>
        /// 断开连接
        /// </summary>
        public void Disconnect()
        {
            try
            {
                _cts.Cancel();
                _client?.Close();
                LogService.Instance.Info($"{ModuleName} 光源已断开", ModuleName);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
        }

        #endregion

        #region 事件处理

        /// <summary>
        /// 客户端连接成功处理
        /// </summary>
        private void HandleClientConnected(SocketClientHelper helper)
        {
            LogService.Instance.Info($"{ModuleName} 光源连接成功", ModuleName);
            OnConnected?.Invoke();

            // 连接成功后自动读取当前状态
            Task.Run(() =>
            {
                Thread.Sleep(500);
                RefreshAllStatus();
            });
        }

        /// <summary>
        /// 客户端断开处理
        /// </summary>
        private void HandleClientClose(SocketClientHelper helper)
        {
            LogService.Instance.Info($"{ModuleName} 光源连接断开", ModuleName);
            OnDisconnected?.Invoke();
        }

        /// <summary>
        /// 接收消息处理
        /// </summary>
        private void HandleReceiveMessage(byte[] data, SocketClientHelper helper)
        {
            try
            {
                _messageList.Add(data);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
        }

        /// <summary>
        /// 消息解析处理 - 更新 LightControlInfo 状态
        /// </summary>
        private void HandleMessage(byte[] message)
        {
            LogService.Instance.Info($"{ModuleName}:{ToHexString(message).Trim()}", ModuleName);

            if (message.Length < 5)
            {
                LogService.Instance.Warn($"接收数据长度不足，设置光源参数可能失败", ModuleName);
                return;
            }

            bool statusChanged = false;

            lock (_statusLock)
            {
                switch (_curFunctionCode)
                {
                    case (ushort)LightFunctionCode.Intensity:
                        if (message.Length >= 7)
                        {
                            ushort value = (ushort)((message[5] << 8) | message[6]);
                            if (_lightControlInfo.Intensity != value)
                            {
                                _lightControlInfo.Intensity = value;
                                statusChanged = true;
                                OnIntensityChanged?.Invoke(value);
                            }
                            LogService.Instance.Info($"{ModuleName} 亮度值: {value}", ModuleName);
                        }
                        break;

                    case (ushort)LightFunctionCode.TriggerMode:
                        if (message.Length >= 7)
                        {
                            bool isNcMode = message[6] == 0x00;
                            if (_lightControlInfo.IsInNcMode != isNcMode)
                            {
                                _lightControlInfo.IsInNcMode = isNcMode;
                                statusChanged = true;
                                OnTriggerModeChanged?.Invoke(isNcMode);
                            }
                            LogService.Instance.Info($"{ModuleName} 触发模式: {(isNcMode ? "常亮" : "触发")}", ModuleName);
                        }
                        break;

                    case (ushort)LightFunctionCode.LightSwitch:
                        if (message.Length >= 7)
                        {
                            bool isOn = message[6] == 0x01;
                            if (_lightControlInfo.IsOn != isOn)
                            {
                                _lightControlInfo.IsOn = isOn;
                                statusChanged = true;
                                OnSwitchChanged?.Invoke(isOn);
                            }
                            LogService.Instance.Info($"{ModuleName} 开关状态: {(isOn ? "开启" : "关闭")}", ModuleName);
                        }
                        break;

                    default:
                        break;
                }
            }

            // 通知状态变化
            if (statusChanged)
            {
                HandleLightStatus?.Invoke(_lightControlInfo);
                OnStatusChanged?.Invoke(_lightControlInfo);
            }

            _curFunctionCode = 0x0000;
        }

        #endregion

        #region 发送命令

        /// <summary>
        /// 发送命令
        /// </summary>
        /// <param name="cmd">命令字节数组</param>
        /// <returns>是否发送成功</returns>
        public bool SendCommand(byte[] cmd)
        {
            try
            {
                LogService.Instance.Info($"开始发送命令", ModuleName);

                // 如果未连接，尝试重连
                if (!IsConnected)
                {
                    for (int i = 0; i < 10; i++)
                    {
                        if (!IsConnected)
                        {
                            LogService.Instance.Warn($"通讯未连接，尝试重连 ({i + 1}/10)", ModuleName);
                            _client?.Connect();
                            Thread.Sleep(1000);
                        }
                        else
                        {
                            break;
                        }
                    }
                }

                if (IsConnected)
                {
                    LogService.Instance.Info($"发送: {BitConverter.ToString(cmd)}", ModuleName);
                    _client!.SendBytes(cmd);
                    LogService.Instance.Info($"发送完成", ModuleName);
                    return true;
                }

                LogService.Instance.Error($"发送失败：无法建立连接", ModuleName);
                return false;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}:{ex}", ModuleName);
                return false;
            }
        }

        #endregion

        #region 状态管理方法

        /// <summary>
        /// 应用当前 LightControlInfo 的所有设置到光源
        /// </summary>
        public void ApplyCurrentSettings()
        {
            try
            {
                if (!LightInfo.Enable)
                {
                    LogService.Instance.Warn($"{ModuleName} 光源未启用", ModuleName);
                    return;
                }

                LogService.Instance.Info($"{ModuleName} 开始应用当前设置", ModuleName);

                lock (_statusLock)
                {
                    // 1. 先设置触发模式
                    SetRedLightTriggerMode(_lightControlInfo.IsInNcMode);
                    Thread.Sleep(150);

                    // 2. 设置亮度
                    SetRedLightIntensity(_lightControlInfo.Intensity);
                    Thread.Sleep(150);

                    // 3. 最后设置开关
                    SetRedLightSwitch(_lightControlInfo.IsOn);
                }

                LogService.Instance.Info($"{ModuleName} 设置应用完成 - 亮度:{_lightControlInfo.Intensity}, " +
                    $"模式:{(_lightControlInfo.IsInNcMode ? "常亮" : "触发")}, " +
                    $"开关:{(_lightControlInfo.IsOn ? "开" : "关")}", ModuleName);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
        }

        /// <summary>
        /// 从光源读取所有状态并更新 LightControlInfo
        /// </summary>
        public void RefreshAllStatus()
        {
            try
            {
                if (!LightInfo.Enable)
                {
                    LogService.Instance.Warn($"{ModuleName} 光源未启用", ModuleName);
                    return;
                }

                LogService.Instance.Info($"{ModuleName} 开始刷新状态", ModuleName);

                GetRedLightIntensity();
                Thread.Sleep(200);

                GetRedLightTriggerMode();
                Thread.Sleep(200);

                GetRedLightSwitch();

                LogService.Instance.Info($"{ModuleName} 状态刷新完成", ModuleName);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
        }

        /// <summary>
        /// 更新亮度值并同步到光源
        /// </summary>
        /// <param name="intensity">亮度值 (0-255)</param>
        public void UpdateIntensity(int intensity)
        {
            lock (_statusLock)
            {
                _lightControlInfo.Intensity = intensity;
                SetRedLightIntensity(intensity);
            }
        }

        /// <summary>
        /// 更新触发模式并同步到光源
        /// </summary>
        /// <param name="isNcMode">true=常亮模式, false=触发模式</param>
        public void UpdateTriggerMode(bool isNcMode)
        {
            lock (_statusLock)
            {
                _lightControlInfo.IsInNcMode = isNcMode;
                SetRedLightTriggerMode(isNcMode);
            }
        }

        /// <summary>
        /// 更新开关状态并同步到光源
        /// </summary>
        /// <param name="isOn">true=开启, false=关闭</param>
        public void UpdateSwitchState(bool isOn)
        {
            lock (_statusLock)
            {
                _lightControlInfo.IsOn = isOn;
                SetRedLightSwitch(isOn);
            }
        }

        /// <summary>
        /// 开灯（使用当前亮度和模式设置）
        /// </summary>
        public void TurnOn()
        {
            UpdateSwitchState(true);
        }

        /// <summary>
        /// 关灯
        /// </summary>
        public void TurnOff()
        {
            UpdateSwitchState(false);
        }

        /// <summary>
        /// 开灯并设置亮度
        /// </summary>
        /// <param name="intensity">亮度值</param>
        public void TurnOnWithIntensity(int intensity)
        {
            lock (_statusLock)
            {
                _lightControlInfo.Intensity = intensity;
                _lightControlInfo.IsOn = true;

                SetRedLightIntensity(intensity);
                Thread.Sleep(100);
                SetRedLightSwitch(true);
            }
        }

        /// <summary>
        /// 批量更新状态
        /// </summary>
        /// <param name="intensity">亮度值</param>
        /// <param name="isOn">开关状态</param>
        /// <param name="isNcMode">触发模式</param>
        public void UpdateAllSettings(int intensity, bool isOn, bool isNcMode)
        {
            lock (_statusLock)
            {
                _lightControlInfo.Intensity = intensity;
                _lightControlInfo.IsOn = isOn;
                _lightControlInfo.IsInNcMode = isNcMode;
            }

            ApplyCurrentSettings();
        }

        /// <summary>
        /// 使用新的 LightControlInfo 更新并应用
        /// </summary>
        /// <param name="newControlInfo">新的控制状态</param>
        public void ApplyNewSettings(LightControlInfo newControlInfo)
        {
            if (newControlInfo == null)
            {
                LogService.Instance.Warn($"{ModuleName} 传入的控制信息为空", ModuleName);
                return;
            }

            lock (_statusLock)
            {
                _lightControlInfo.Intensity = newControlInfo.Intensity;
                _lightControlInfo.IsOn = newControlInfo.IsOn;
                _lightControlInfo.IsInNcMode = newControlInfo.IsInNcMode;
            }

            ApplyCurrentSettings();
        }

        /// <summary>
        /// 获取当前状态的副本
        /// </summary>
        /// <returns>LightControlInfo 的副本</returns>
        public LightControlInfo GetCurrentStatusCopy()
        {
            lock (_statusLock)
            {
                return new LightControlInfo
                {
                    Intensity = _lightControlInfo.Intensity,
                    IsOn = _lightControlInfo.IsOn,
                    IsInNcMode = _lightControlInfo.IsInNcMode
                };
            }
        }

        #endregion

        #region ILightControl 接口实现 - 设置命令

        /// <summary>
        /// 设置亮度
        /// </summary>
        /// <param name="intensity">亮度值 (0-255)</param>
        public void SetRedLightIntensity(int intensity)
        {
            try
            {
                if (!LightInfo.Enable)
                {
                    LogService.Instance.Warn($"{ModuleName} 光源未启用", ModuleName);
                    return;
                }

                var frame = new ModbusFrame();
                frame.AddByte(LightInfo.SlaveId);
                frame.AddByte((byte)ModbusFunctionCode.WriteSingleRegister);
                frame.AddUInt16((ushort)LightFunctionCode.Intensity);
                frame.AddUInt16((ushort)intensity);
                frame.AddByte(0x00);
                frame.AddCRC();

                LogService.Instance.Info($"设置{ModuleName}亮度: {intensity}", ModuleName);
                SendCommand(frame.ToArray());
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
        }

        /// <summary>
        /// 设置触发模式
        /// </summary>
        /// <param name="isNcMode">true=常亮模式(NC), false=触发模式</param>
        public void SetRedLightTriggerMode(bool isNcMode)
        {
            try
            {
                if (!LightInfo.Enable)
                {
                    LogService.Instance.Warn($"{ModuleName} 光源未启用", ModuleName);
                    return;
                }

                var frame = new ModbusFrame();
                frame.AddByte(LightInfo.SlaveId);
                frame.AddByte((byte)ModbusFunctionCode.WriteSingleRegister);
                frame.AddUInt16((ushort)LightFunctionCode.TriggerMode);
                frame.AddUInt16((ushort)(isNcMode ? 0x00 : 0x02));
                frame.AddByte(0x00);
                frame.AddCRC();

                LogService.Instance.Info($"设置{ModuleName}触发模式: {(isNcMode ? "常亮" : "触发")}", ModuleName);
                SendCommand(frame.ToArray());
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
        }

        /// <summary>
        /// 设置光源开启/关闭
        /// </summary>
        /// <param name="isOn">true=开启, false=关闭</param>
        public void SetRedLightSwitch(bool isOn)
        {
            try
            {
                if (!LightInfo.Enable)
                {
                    LogService.Instance.Warn($"{ModuleName} 光源未启用", ModuleName);
                    return;
                }

                var frame = new ModbusFrame();
                frame.AddByte(LightInfo.SlaveId);
                frame.AddByte((byte)ModbusFunctionCode.WriteSingleRegister);
                frame.AddUInt16((ushort)LightFunctionCode.LightSwitch);
                frame.AddUInt16((ushort)(isOn ? 0x01 : 0x00));
                frame.AddByte(0x00);
                frame.AddCRC();

                LogService.Instance.Info($"设置{ModuleName}开关: {(isOn ? "开启" : "关闭")}", ModuleName);
                SendCommand(frame.ToArray());
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
        }

        #endregion

        #region ILightControl 接口实现 - 读取命令

        /// <summary>
        /// 读取亮度值
        /// </summary>
        public void GetRedLightIntensity()
        {
            try
            {
                if (!LightInfo.Enable)
                {
                    LogService.Instance.Warn($"{ModuleName} 光源未启用", ModuleName);
                    return;
                }

                var frame = new ModbusFrame();
                frame.AddByte(LightInfo.SlaveId);
                frame.AddByte((byte)ModbusFunctionCode.ReadHoldingRegisters);
                frame.AddUInt16((ushort)LightFunctionCode.Intensity);
                frame.AddUInt16(0x01);
                frame.AddCRC();

                _curFunctionCode = (ushort)LightFunctionCode.Intensity;
                LogService.Instance.Info($"读取{ModuleName}亮度值", ModuleName);
                SendCommand(frame.ToArray());
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
        }

        /// <summary>
        /// 读取触发模式
        /// </summary>
        public void GetRedLightTriggerMode()
        {
            try
            {
                if (!LightInfo.Enable)
                {
                    LogService.Instance.Warn($"{ModuleName} 光源未启用", ModuleName);
                    return;
                }

                var frame = new ModbusFrame();
                frame.AddByte(LightInfo.SlaveId);
                frame.AddByte((byte)ModbusFunctionCode.ReadHoldingRegisters);
                frame.AddUInt16((ushort)LightFunctionCode.TriggerMode);
                frame.AddUInt16(0x01);
                frame.AddCRC();

                _curFunctionCode = (ushort)LightFunctionCode.TriggerMode;
                LogService.Instance.Info($"读取{ModuleName}触发模式", ModuleName);
                SendCommand(frame.ToArray());
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
        }

        /// <summary>
        /// 读取光源开启/关闭状态
        /// </summary>
        public void GetRedLightSwitch()
        {
            try
            {
                if (!LightInfo.Enable)
                {
                    LogService.Instance.Warn($"{ModuleName} 光源未启用", ModuleName);
                    return;
                }

                var frame = new ModbusFrame();
                frame.AddByte(LightInfo.SlaveId);
                frame.AddByte((byte)ModbusFunctionCode.ReadHoldingRegisters);
                frame.AddUInt16((ushort)LightFunctionCode.LightSwitch);
                frame.AddUInt16(0x01);
                frame.AddCRC();

                _curFunctionCode = (ushort)LightFunctionCode.LightSwitch;
                LogService.Instance.Info($"读取{ModuleName}开关状态", ModuleName);
                SendCommand(frame.ToArray());
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
        }

        #endregion

        #region 辅助方法

        /// <summary>
        /// 将字节数组转换为16进制字符串
        /// </summary>
        private string ToHexString(byte[] bytes, bool withSpace = true)
        {
            if (bytes == null || bytes.Length == 0)
                return string.Empty;

            return withSpace
                ? BitConverter.ToString(bytes).Replace("-", " ")
                : BitConverter.ToString(bytes).Replace("-", "");
        }

        /// <summary>
        /// 获取光源类型名称
        /// </summary>
        public string GetLightTypeName()
        {
            return LightInfo.CameraType.ToString();
        }

        /// <summary>
        /// 获取连接信息
        /// </summary>
        public string GetConnectionInfo()
        {
            return $"{LightInfo.TcpIpAddress}:{LightInfo.TcpPort} (SlaveId:{LightInfo.SlaveId}, Channel:{LightInfo.ChannelNum})";
        }

        /// <summary>
        /// 获取当前状态摘要
        /// </summary>
        public string GetStatusSummary()
        {
            lock (_statusLock)
            {
                return $"亮度:{_lightControlInfo.Intensity}, " +
                       $"开关:{(_lightControlInfo.IsOn ? "开" : "关")}, " +
                       $"模式:{(_lightControlInfo.IsInNcMode ? "常亮" : "触发")}";
            }
        }

        #endregion

        #region IDisposable 实现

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
                    // 关灯后再断开
                    if (IsConnected && _lightControlInfo.IsOn)
                    {
                        TurnOff();
                        Thread.Sleep(100);
                    }

                    Disconnect();
                    _cts?.Dispose();
                    _messageList?.Dispose();
                }
                _disposed = true;
            }
        }

        /// <summary>
        /// 析构函数
        /// </summary>
        ~LightTable()
        {
            Dispose(false);
        }

        #endregion
    }
}