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
    public class LightTable : ILightControl, IDisposable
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

        #endregion

        #region 公共属性

        /// <summary>
        /// 光源配置信息
        /// </summary>
        public LightInfo LightInfo { get; set; }

        /// <summary>
        /// 光源状态设置
        /// </summary>
        public LightControlInfo lightControlInfo { get; set; }

        /// <summary>
        /// 模块名称（用于日志记录）
        /// </summary>
        public string ModuleName { get; set; }

        /// <summary>
        /// 是否连接
        /// </summary>
        public bool IsConnected
        {
            get
            {
                return _client?.IsConnected ?? false;
            }
        }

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

        #endregion

        #region 构造函数

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="lightInfo">光源配置信息</param>
        public LightTable(LightInfo lightInfo)
        {
            LightInfo = lightInfo ?? throw new ArgumentNullException(nameof(lightInfo));
            ModuleName = $"{lightInfo.LightType}Light";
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
                        // 正常取消，退出循环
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
        /// 消息解析处理
        /// </summary>
        private void HandleMessage(byte[] message)
        {
            LogService.Instance.Info($"{ModuleName}:{ToHexString(message).Trim()}", ModuleName);

            if (message.Length < 5)
            {
                LogService.Instance.Warn($"接收数据长度不足，设置光源参数可能失败", ModuleName);
                return;
            }

            LightControlInfo status = new LightControlInfo();

            switch (_curFunctionCode)
            {
                case (ushort)LightFunctionCode.Intensity:
                    ushort value = (ushort)((message[5] << 8) | message[6]);
                    status.Intensity = value;
                    HandleLightStatus?.Invoke(status);
                    break;

                case (ushort)LightFunctionCode.TriggerMode:
                    status.IsInNcMode = message[6] == 0x00;
                    HandleLightStatus?.Invoke(status);
                    break;

                case (ushort)LightFunctionCode.LightSwitch:
                    status.IsOn = message[6] == 0x01;
                    HandleLightStatus?.Invoke(status);
                    break;

                default:
                    break;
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
                frame.AddByte(LightInfo.SlaveId);                           // 使用配置的从站ID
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
        /// <param name="bInNc">true=常亮模式(NC), false=触发模式</param>
        public void SetRedLightTriggerMode(bool bInNc)
        {
            try
            {
                if (!LightInfo.Enable)
                {
                    LogService.Instance.Warn($"{ModuleName} 光源未启用", ModuleName);
                    return;
                }

                var frame = new ModbusFrame();
                frame.AddByte(LightInfo.SlaveId);                           // 使用配置的从站ID
                frame.AddByte((byte)ModbusFunctionCode.WriteSingleRegister);
                frame.AddUInt16((ushort)LightFunctionCode.TriggerMode);
                frame.AddUInt16((ushort)(bInNc ? 0x00 : 0x02));
                frame.AddByte(0x00);
                frame.AddCRC();

                LogService.Instance.Info($"设置{ModuleName}触发模式: {(bInNc ? "常亮" : "触发")}", ModuleName);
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
        /// <param name="bIsOn">true=开启, false=关闭</param>
        public void SetRedLightSwitch(bool bIsOn)
        {
            try
            {
                if (!LightInfo.Enable)
                {
                    LogService.Instance.Warn($"{ModuleName} 光源未启用", ModuleName);
                    return;
                }

                var frame = new ModbusFrame();
                frame.AddByte(LightInfo.SlaveId);                           // 使用配置的从站ID
                frame.AddByte((byte)ModbusFunctionCode.WriteSingleRegister);
                frame.AddUInt16((ushort)LightFunctionCode.LightSwitch);
                frame.AddUInt16((ushort)(bIsOn ? 0x01 : 0x00));
                frame.AddByte(0x00);
                frame.AddCRC();

                LogService.Instance.Info($"设置{ModuleName}开关: {(bIsOn ? "开启" : "关闭")}", ModuleName);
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
                frame.AddByte(LightInfo.SlaveId);                           // 使用配置的从站ID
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
                frame.AddByte(LightInfo.SlaveId);                           // 使用配置的从站ID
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
                frame.AddByte(LightInfo.SlaveId);                           // 使用配置的从站ID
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
        /// <param name="bytes">字节数组</param>
        /// <param name="withSpace">是否用空格分隔字节</param>
        /// <returns>16进制字符串</returns>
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
        /// <returns>光源类型名称</returns>
        public string GetLightTypeName()
        {
            return LightInfo.LightType.ToString();
        }

        /// <summary>
        /// 获取连接信息
        /// </summary>
        /// <returns>连接信息字符串</returns>
        public string GetConnectionInfo()
        {
            return $"{LightInfo.TcpIpAddress}:{LightInfo.TcpPort} (SlaveId:{LightInfo.SlaveId}, Channel:{LightInfo.ChannelNum})";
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
        /// <param name="disposing">是否释放托管资源</param>
        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    // 释放托管资源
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