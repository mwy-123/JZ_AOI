using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.Light
{
    public struct RedLightStatus
    {
        public int Intensity;
        public bool IsOn;
        public bool IsInNcMode;
    }
    public class RedLightService : ILightControl
    {
        public enum RedLightFunctionCode : ushort
        {
            Intensity = 0x01,
            TriggerMode = 0x51,
            RedLightSwitch = 0x0613
        }

        ushort curFunctionCode = 0x0000;
        public string ModuleName { get; set; } = "RedLight";
        private SocketClientHelper? Client { get; set; }
        CancellationTokenSource cts = new CancellationTokenSource();
        BlockingCollection<byte[]> MessageList = new BlockingCollection<byte[]>();
        byte slaveId = 1;
        public Action<RedLightStatus>? HandleRedLightIntensity;

        public bool IsConnected {

            get
            {
                if (Client != null)
                {
                    return Client!.IsConnected;
                }
                else
                {
                    return false;
                }
            }
        }
        public void Connect(string ip, int port)
        {
            Client = new SocketClientHelper(ip, port);
            Client.HandleClientClose = new Action<SocketClientHelper>(HandleClientClose);
            Client.HandleClientConnected = new Action<SocketClientHelper>(HandleClientConnected);
            Client.HandleReceiveMessage = new Action<byte[], SocketClientHelper>(HandleReceiveMessage);
            Client.Connect();
            Task.Run(() =>
            {
                while (true)
                {
                    if (cts.IsCancellationRequested)
                    {
                        break;
                    }
                    foreach (var message in MessageList.GetConsumingEnumerable())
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

            }, cts.Token);

        }
        private void HandleClientConnected(SocketClientHelper helper)
        {
            LogService.Instance.Info("红外光源连接", ModuleName);
        }

        private void HandleClientClose(SocketClientHelper helper)
        {
            LogService.Instance.Info("红外光源断开", ModuleName);
        }
        private void HandleReceiveMessage(byte[] data, SocketClientHelper helper)
        {
            try
            {
                MessageList.Add(data);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }

        }
        private void HandleMessage(byte[] message)
        {
            LogService.Instance.Info($"{ModuleName}:{ToHexString(message).Trim()}", ModuleName);
            if (message.Length < 5)
            {
                LogService.Instance.Info($"设置光源参数失败", ModuleName);
            }
            RedLightStatus status;
            switch (curFunctionCode)
            {
                case (ushort)RedLightFunctionCode.Intensity:

                    ushort value = (ushort)((message[5] << 8) | message[6]);
                    status = new RedLightStatus()
                    {
                        Intensity = value
                    };
                    HandleRedLightIntensity?.Invoke(status);
                    break;
                case (ushort)RedLightFunctionCode.TriggerMode:
                    status = new RedLightStatus()
                    {
                        IsInNcMode = message[6] == 0x00
                    };
                    HandleRedLightIntensity?.Invoke(status);
                    break;
                case (ushort)RedLightFunctionCode.RedLightSwitch:
                    status = new RedLightStatus()
                    {
                        IsOn = message[6] == 0x01
                    };
                    HandleRedLightIntensity?.Invoke(status);
                    break;
                default:
                    curFunctionCode = 0x0000;
                    break;
            }
            curFunctionCode = 0x0000;
        }

        public bool SendCommand(byte[] cmd)
        {
            try
            {
                LogService.Instance.Info($"开始发送", ModuleName);
                if (!IsConnected)
                {
                    for (int i = 0; i < 10; i++)
                    {
                        if (!IsConnected)
                        {

                            LogService.Instance.Info($"通讯未连接", ModuleName);
                            Client?.Connect();
                            Thread.Sleep(1000);
                        }
                    }
                }
                if (IsConnected)
                {
                    LogService.Instance.Info($"发送:{BitConverter.ToString(cmd)}", ModuleName);

                    Client!.SendBytes(cmd);
                    LogService.Instance.Info($"结束发送", ModuleName);
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{ex}", ModuleName);
            }
            return false;
        }

        public void Disconnect()
        {
            try
            {
                cts.Cancel();
                Client?.Close();
                LogService.Instance.Info("红外光源断开", ModuleName);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
        }
        #region 光源控制命令
        /// <summary>
        /// 设置亮度
        /// </summary>
        /// <param name="intensity">亮度值</param>
        public void SetRedLightIntensity(int intensity)
        {
            try
            {
                var frame = new ModbusFrame();
                frame.AddByte(slaveId);
                frame.AddByte((byte)ModbusFunctionCode.WriteSingleRegister);
                frame.AddUInt16((ushort)RedLightFunctionCode.Intensity);
                frame.AddUInt16((ushort)intensity);
                frame.AddByte(00);
                frame.AddCRC();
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
        /// <param name="bInNc">是否常亮</param>
        public void SetRedLightTriggerMode(bool bInNc)
        {
            try
            {
                var frame = new ModbusFrame();
                frame.AddByte(slaveId);
                frame.AddByte((byte)ModbusFunctionCode.WriteSingleRegister);
                frame.AddUInt16((ushort)RedLightFunctionCode.TriggerMode);
                frame.AddUInt16((ushort)(bInNc ? 00 : 02));
                frame.AddByte(00);
                frame.AddCRC();
                SendCommand(frame.ToArray());
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
        }

        /// <summary>
        /// 设置红光开启/关闭
        /// </summary>
        /// <param name="bIsOn">是否打开</param>
        public void SetRedLightSwitch(bool bIsOn)
        {
            try
            {
                var frame = new ModbusFrame();
                frame.AddByte(slaveId);
                frame.AddByte((byte)ModbusFunctionCode.WriteSingleRegister);
                frame.AddUInt16((ushort)RedLightFunctionCode.RedLightSwitch);
                frame.AddUInt16((ushort)(bIsOn ? 0x01 : 0x00));
                frame.AddByte(00);
                frame.AddCRC();
                SendCommand(frame.ToArray());
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
        }

        /// <summary>
        /// 读取亮度值
        /// </summary>
        public void GetRedLightIntensity()
        {
            var frame = new ModbusFrame();
            frame.AddByte(slaveId);
            frame.AddByte((byte)ModbusFunctionCode.ReadHoldingRegisters);
            frame.AddUInt16((ushort)RedLightFunctionCode.Intensity);
            frame.AddUInt16(0x01);
            frame.AddCRC();
            curFunctionCode = (ushort)RedLightFunctionCode.Intensity;
            SendCommand(frame.ToArray());
        }
        /// <summary>
        /// 读取触发模式
        /// </summary>
        /// <param name="bInNc">是否常亮</param>
        public void GetRedLightTriggerMode()
        {
            try
            {
                var frame = new ModbusFrame();
                frame.AddByte(slaveId);
                frame.AddByte((byte)ModbusFunctionCode.ReadHoldingRegisters);
                frame.AddUInt16((ushort)RedLightFunctionCode.TriggerMode);
                frame.AddUInt16(0x01);
                frame.AddCRC();
                curFunctionCode = (ushort)RedLightFunctionCode.TriggerMode;
                SendCommand(frame.ToArray());
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
        }

        /// <summary>
        /// 读取红光开启/关闭
        /// </summary>
        /// <param name="bIsOn">是否打开</param>
        public void GetRedLightSwitch()
        {
            try
            {
                var frame = new ModbusFrame();
                frame.AddByte(slaveId);
                frame.AddByte((byte)ModbusFunctionCode.ReadHoldingRegisters);
                frame.AddUInt16((ushort)RedLightFunctionCode.RedLightSwitch);
                frame.AddUInt16(0x01);
                frame.AddCRC();
                curFunctionCode = (ushort)RedLightFunctionCode.RedLightSwitch;
                SendCommand(frame.ToArray());
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
        }




        #endregion
        /// <summary>
        /// 将字节数组转换为16进制字符串（默认带空格分隔）
        /// </summary>
        /// <param name="bytes">字节数组</param>
        /// <param name="withSpace">是否用空格分隔字节</param>
        /// <returns>16进制字符串</returns>
        private string ToHexString(byte[] bytes, bool withSpace = true)
        {
            if (bytes == null || bytes.Length == 0)
                return string.Empty;

            if (withSpace)
            {
                return BitConverter.ToString(bytes).Replace("-", " ");
            }
            else
            {
                return BitConverter.ToString(bytes).Replace("-", "");
            }
        }
    }
}
