using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Light;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Globals.Light
{
    public class WhiteLight : ILightControl, IDisposable
    {
        /// <summary>
        /// Socket客户端
        /// </summary>
        private SocketClientHelper? _client;
        /// <summary>
        /// 光源配置信息
        /// </summary>
        public LightInfo LightInfo { get; set; }
        /// <summary>
        /// 光源控制状态信息（私有字段）
        /// </summary>
        private LightControlInfo _lightControlInfo;
        /// <summary>
        /// 取消令牌源
        /// </summary>
        private CancellationTokenSource _cts = new CancellationTokenSource();

        /// <summary>
        /// 模块名称（用于日志记录）
        /// </summary>
        public string ModuleName = "WhiteLight";
        /// <summary>
        /// 状态同步锁
        /// </summary>
        private readonly object _statusLock = new object();

        /// <summary>
        /// 消息队列
        /// </summary>
        private BlockingCollection<byte[]> _messageList = new BlockingCollection<byte[]>();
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

        public bool CurrentIsOn { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }
        public bool CurrentIsNcMode { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

        public void Connect()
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

                _client = new SocketClientHelper("192.168.0.2", 40001);
                _client.HandleClientClose = new Action<SocketClientHelper>(HandleClientClose);
                _client.HandleClientConnected = new Action<SocketClientHelper>(HandleClientConnected);
                _client.HandleReceiveMessage = new Action<byte[], SocketClientHelper>(HandleReceiveMessage);
                _client.Connect();

                // 启动消息处理任务
                StartMessageProcessingTask();

                //LogService.Instance.Info($"{ModuleName} 开始连接 {ip}:{port}", ModuleName);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
        }

        public void Disconnect()
        {
            throw new NotImplementedException();
        }

        public void Dispose()
        {
            throw new NotImplementedException();
        }

        public void GetRedLightIntensity()
        {
            throw new NotImplementedException();
        }

        public void GetRedLightSwitch()
        {
            throw new NotImplementedException();
        }

        public void GetRedLightTriggerMode()
        {
            throw new NotImplementedException();
        }

        public void SetRedLightIntensity(int intensity)
        {
            try
            {
                if (!LightInfo.Enable)
                {
                    LogService.Instance.Warn($"{ModuleName} 光源未启用", ModuleName);
                    return;
                }
                if (intensity < 0 || intensity > 1024)
                {
                    LogService.Instance.Warn($"强度值超出范围，有效范围: 0-{1024}");
                    return;
                }
                string intensityStr = intensity.ToString("D4");
                string command = $"@00F{intensityStr}\r\n";

                LogService.Instance.Info($"设置{ModuleName}亮度: {intensity}", ModuleName);
                SendCommand(command);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
        }

        public void SetRedLightSwitch(bool bIsOn)
        {
            
            try
            {
                if (!LightInfo.Enable)
                {
                    LogService.Instance.Warn($"{ModuleName} 光源未启用", ModuleName);
                    return;
                }

                string command = bIsOn? "@00L1\r\n" : "@00L0\r\n";

                LogService.Instance.Info($"设置{ModuleName}开关: {(bIsOn ? "开启" : "关闭")}", ModuleName);
                SendCommand(command);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
        }

        public void SetRedLightTriggerMode(bool bInNc)
        {
            throw new NotImplementedException();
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
        #region 事件处理

        /// <summary>
        /// 客户端连接成功处理
        /// </summary>
        private void HandleClientConnected(SocketClientHelper helper)
        {
            LogService.Instance.Info($"{ModuleName} 光源连接成功", ModuleName);
            //OnConnected?.Invoke();

            // 连接成功后自动读取当前状态
            Task.Run(() =>
            {
                Thread.Sleep(500);
                //RefreshAllStatus();
            });
        }

        /// <summary>
        /// 客户端断开处理
        /// </summary>
        private void HandleClientClose(SocketClientHelper helper)
        {
            LogService.Instance.Info($"{ModuleName} 光源连接断开", ModuleName);
            //OnDisconnected?.Invoke();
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
            //LogService.Instance.Info($"{ModuleName}:{ToHexString(message).Trim()}", ModuleName);
            string str = BitConverter.ToString(message).Replace("-", " ");
            if (message.Length < 5)
            {
                LogService.Instance.Warn($"接收数据长度不足，设置光源参数可能失败", ModuleName);
                return;
            }

            bool statusChanged = false;

        }

        #endregion
        #region 发送命令

        /// <summary>
        /// 发送命令
        /// </summary>
        /// <param name="cmd">命令字节数组</param>
        /// <returns>是否发送成功</returns>
        public bool SendCommand(string cmd)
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
                    LogService.Instance.Info($"发送: {cmd}", ModuleName);
                    _client!.SendString(cmd);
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
    }
}
