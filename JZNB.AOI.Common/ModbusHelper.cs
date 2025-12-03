using JZNB.AOI.Logging;
using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Common
{
    public class ModbusHelper 
    {
        private bool _isDisposed = false;
        private readonly object _syncLock = new object();

        #region 配置参数
        /// <summary>
        /// 设备地址 
        /// </summary>
        public byte SlaveId { get; set; }

        /// <summary>
        /// 通讯串口
        /// </summary>
        ComLinkHelper ComLink;

        /// <summary>
        /// 帧间延迟(ms)
        /// </summary>
        public int InterFrameDelay { get; set; } = 5;

        /// <summary>
        /// 重试次数
        /// </summary>
        public int RetryCount { get; set; } = 3;

        #endregion

        #region 事件
        public event Action<bool> ConnectionStateChanged;
        #endregion

        #region 构造函数
        /// <summary>
        /// 构造函数
        /// </summary>
        public ModbusHelper(ComLinkHelper comLink, byte deviceAddress = 1)
        {
            ComLink=comLink;
            SlaveId = deviceAddress;
        }
        #endregion

        #region Modbus功能方法
        /// <summary>
        /// 读取保持寄存器
        /// </summary>
        public ushort[] ReadHoldingRegisters(ushort startAddress, ushort numberOfPoints)
        {
            return ExecuteWithRetry(() => ReadHoldingRegistersInternal(startAddress, numberOfPoints));
        }

        /// <summary>
        /// 读取输入寄存器
        /// </summary>
        public ushort[] ReadInputRegisters(ushort startAddress, ushort numberOfPoints)
        {
            return ExecuteWithRetry(() => ReadInputRegistersInternal(startAddress, numberOfPoints));
        }

        /// <summary>
        /// 写入单个寄存器
        /// </summary>
        public void WriteSingleRegister(ushort address, ushort value)
        {
            ExecuteWithRetry(() => WriteSingleRegisterInternal(address, value));
        }

        /// <summary>
        /// 写入多个寄存器
        /// </summary>
        public void WriteMultipleRegisters(ushort startAddress, ushort[] data)
        {
            ExecuteWithRetry(() => WriteMultipleRegistersInternal(startAddress, data));
        }
        #endregion

        #region 内部实现方法
        private ushort[] ReadHoldingRegistersInternal(ushort startAddress, ushort numberOfPoints)
        {
            if (numberOfPoints > 125)
                throw new ArgumentException("读取寄存器数量不能超过125");

            // 构建请求帧
            var frame = new ModbusFrame();
            frame.AddByte(SlaveId);
            frame.AddByte((byte)ModbusFunctionCode.ReadHoldingRegisters);
            frame.AddUInt16(startAddress);
            frame.AddUInt16(numberOfPoints);
            frame.AddCRC();

            // 发送请求
            SendFrame(frame.ToArray());

            // 接收响应
            byte[] response = ReceiveResponse(5 + numberOfPoints * 2);

            // 解析响应
            var modbusResponse = new ModbusResponse(response);
            modbusResponse.Validate(SlaveId, ModbusFunctionCode.ReadHoldingRegisters);

            // 跳过从站ID和功能码
            modbusResponse.ReadByte(); // slaveId
            modbusResponse.ReadByte(); // functionCode

            // 读取数据字节数
            byte byteCount = modbusResponse.ReadByte();
            if (byteCount != numberOfPoints * 2)
                throw new ModbusException(ModbusExceptionCode.IllegalDataValue, "返回数据长度不匹配");

            // 读取寄存器数据
            ushort[] registers = new ushort[numberOfPoints];
            for (int i = 0; i < numberOfPoints; i++)
            {
                registers[i] = modbusResponse.ReadUInt16();
            }

            //LogService.Instance.Info($"读取保持寄存器 [0x{startAddress:X4}], 数量: {numberOfPoints}");
            return registers;
        }

        private ushort[] ReadInputRegistersInternal(ushort startAddress, ushort numberOfPoints)
        {
            if (numberOfPoints > 125)
                throw new ArgumentException("读取寄存器数量不能超过125");

            // 构建请求帧
            var frame = new ModbusFrame();
            frame.AddByte(SlaveId);
            frame.AddByte((byte)ModbusFunctionCode.ReadInputRegisters);
            frame.AddUInt16(startAddress);
            frame.AddUInt16(numberOfPoints);
            frame.AddCRC();

            // 发送请求
            SendFrame(frame.ToArray());

            // 接收响应
            byte[] response = ReceiveResponse(5 + numberOfPoints * 2);

            // 解析响应
            var modbusResponse = new ModbusResponse(response);
            modbusResponse.Validate(SlaveId, ModbusFunctionCode.ReadInputRegisters);

            // 跳过从站ID和功能码
            modbusResponse.ReadByte(); // slaveId
            modbusResponse.ReadByte(); // functionCode

            // 读取数据字节数
            byte byteCount = modbusResponse.ReadByte();
            if (byteCount != numberOfPoints * 2)
                throw new ModbusException(ModbusExceptionCode.IllegalDataValue, "返回数据长度不匹配");

            // 读取寄存器数据
            ushort[] registers = new ushort[numberOfPoints];
            for (int i = 0; i < numberOfPoints; i++)
            {
                registers[i] = modbusResponse.ReadUInt16();
            }

            LogService.Instance.Info($"读取输入寄存器 [0x{startAddress:X4}], 数量: {numberOfPoints}");
            return registers;
        }

        private void WriteSingleRegisterInternal( ushort address, ushort value)
        {
            // 构建请求帧
            var frame = new ModbusFrame();
            frame.AddByte(SlaveId);
            frame.AddByte((byte)ModbusFunctionCode.WriteSingleRegister);
            frame.AddUInt16(address);
            frame.AddUInt16(value);
            frame.AddCRC();

            // 发送请求
            SendFrame(frame.ToArray());

            // 接收响应
            byte[] response = ReceiveResponse(8);

            // 解析响应
            var modbusResponse = new ModbusResponse(response);
            modbusResponse.Validate(SlaveId, ModbusFunctionCode.WriteSingleRegister);

            LogService.Instance.Info($"写入单个寄存器 [0x{address:X4}] = 0x{value:X4}");
        }

        private void WriteMultipleRegistersInternal(ushort startAddress, ushort[] data)
        {
            if (data.Length > 123)
                throw new ArgumentException("写入寄存器数量不能超过123");

            // 构建请求帧
            var frame = new ModbusFrame();
            frame.AddByte(SlaveId);
            frame.AddByte((byte)ModbusFunctionCode.WriteMultipleRegisters);
            frame.AddUInt16(startAddress);
            frame.AddUInt16((ushort)data.Length);
            frame.AddByte((byte)(data.Length * 2));

            // 添加数据
            foreach (ushort value in data)
            {
                frame.AddUInt16(value);
            }

            frame.AddCRC();

            // 发送请求
            SendFrame(frame.ToArray());

            // 接收响应
            byte[] response = ReceiveResponse(8);

            // 解析响应
            var modbusResponse = new ModbusResponse(response);
            modbusResponse.Validate(SlaveId, ModbusFunctionCode.WriteMultipleRegisters);

            LogService.Instance.Info($"写入多个寄存器 [0x{startAddress:X4}], 数量: {data.Length}");
        }
        #endregion

        #region 底层通信方法
        private void SendFrame(byte[] frame)
        {
            if (!ComLink.IsOpen)
                throw new InvalidOperationException("串口未连接");

            // 添加帧间延迟
            if (InterFrameDelay > 0)
                Thread.Sleep(InterFrameDelay);

            lock (_syncLock)
            {
                ComLink.Write(frame);
            }

            //LogService.Instance.Info($"发送Modbus帧: {BitConverter.ToString(frame)}");
        }

        private byte[] ReceiveResponse(int expectedLength)
        {
            if (!ComLink.IsOpen)
                throw new InvalidOperationException("串口未连接");

            lock (_syncLock)
            {
                // 读取响应头（至少5字节）
                byte[] header = ReadBytes(5);
                if (header.Length < 5)
                    throw new TimeoutException("响应头读取超时");

                // 计算总响应长度
                int totalLength = CalculateResponseLength(header, expectedLength);

                // 如果已经读取了部分数据，读取剩余部分
                if (totalLength > 5)
                {
                    byte[] remaining = ReadBytes(totalLength - 5);
                    byte[] fullResponse = new byte[totalLength];
                    Array.Copy(header, 0, fullResponse, 0, 5);
                    Array.Copy(remaining, 0, fullResponse, 5, remaining.Length);
                    //LogService.Instance.Info($"接收Modbus帧: {BitConverter.ToString(fullResponse)}");
                    return fullResponse;
                }
                else
                {
                    //LogService.Instance.Info($"接收Modbus帧: {BitConverter.ToString(header)}");
                    return header;
                }
            }
        }

        private int CalculateResponseLength(byte[] header, int expectedLength)
        {
            byte functionCode = header[1];

            if (functionCode >= 0x80)
            {
                // 异常响应，固定5字节
                return 5;
            }

            switch ((ModbusFunctionCode)functionCode)
            {
                case ModbusFunctionCode.ReadHoldingRegisters:
                case ModbusFunctionCode.ReadInputRegisters:
                    byte byteCount = header[2];
                    return 5 + byteCount; // 头5字节 + 数据

                case ModbusFunctionCode.WriteSingleRegister:
                case ModbusFunctionCode.WriteMultipleRegisters:
                    return 8; // 固定8字节

                default:
                    return expectedLength;
            }
        }

        private byte[] ReadBytes(int count)
        {
            byte[] buffer = new byte[count];
            int totalBytesRead = 0;

            var startTime = DateTime.Now;

            while (totalBytesRead < count)
            {
                // 检查超时
                if ((DateTime.Now - startTime).TotalMilliseconds > ComLink.TimeoutMs)
                {
                    if (totalBytesRead == 0)
                        throw new TimeoutException("读取超时");
                    break; // 部分读取
                }

                int bytesAvailable = ComLink.BytesToRead;
                if (bytesAvailable > 0)
                {
                    int bytesToRead = Math.Min(count - totalBytesRead, bytesAvailable);
                    int bytesRead = ComLink.Read(buffer, totalBytesRead, bytesToRead);
                    totalBytesRead += bytesRead;
                }
                else
                {
                    Thread.Sleep(1); // 避免CPU占用过高
                }
            }

            if (totalBytesRead < count)
            {
                byte[] result = new byte[totalBytesRead];
                Array.Copy(buffer, result, totalBytesRead);
                return result;
            }

            return buffer;
        }
        #endregion

        #region 重试机制
        private T ExecuteWithRetry<T>(Func<T> operation)
        {
            Exception lastException = null;

            for (int attempt = 0; attempt < RetryCount; attempt++)
            {
                try
                {
                    return operation();
                }
                catch (Exception ex)
                {
                    lastException = ex;
                    if (attempt < RetryCount - 1)
                    {
                        LogService.Instance.Info($"Modbus操作失败，第{attempt + 1}次重试: {ex.Message}");
                        Thread.Sleep(50);
                    }
                }
            }

            throw lastException ?? new Exception("Modbus操作失败");
        }

        private void ExecuteWithRetry(Action operation)
        {
            ExecuteWithRetry<object>(() =>
            {
                operation();
                return null;
            });
        }
        #endregion

        #region 工具方法
        public long RegistersToInt64(ushort[] registers)
        {
            if (registers.Length != 4) return 0;

            byte[] bytes = new byte[8];
            for (int i = 0; i < 4; i++)
            {

                //bytes[i * 2 + 1] = (byte)(registers[i] >> 8);     // 高字节放在高位
                //bytes[i * 2] = (byte)(registers[i] & 0xFF);       // 低字节放在低位
                bytes[i * 2] = (byte)(registers[i] >> 8);     // 高字节
                bytes[i * 2 + 1] = (byte)(registers[i] & 0xFF); // 低字节这里是高位在前低位在后
            }
            byte[] bigEndianBytes = (byte[])bytes.Clone();
            Array.Reverse(bigEndianBytes);
            long bigEndianValue2 = BitConverter.ToInt64(bigEndianBytes, 0);
            return bigEndianValue2;
        }
        public ushort[] Int64ToRegisters(long value)
        {
            // 先得到小端序字节数组
            byte[] littleEndianBytes = BitConverter.GetBytes(value);
            // littleEndianBytes = [0x00, 0x0D, 0x09, 0x02, 0x00, 0x00, 0x00, 0x00]

            // 反转得到大端序
            byte[] bigEndianBytes = (byte[])littleEndianBytes.Clone();
            Array.Reverse(bigEndianBytes);
            ushort[] registers = BigEndianBytesToUshortArray(bigEndianBytes);
            return registers;
        }
        // 大端序字节数组转ushort数组
        public static ushort[] BigEndianBytesToUshortArray(byte[] bigEndianBytes)
        {
            if (bigEndianBytes.Length % 2 != 0)
                throw new ArgumentException("字节数组长度必须是偶数");

            ushort[] registers = new ushort[bigEndianBytes.Length / 2];

            for (int i = 0; i < registers.Length; i++)
            {
                int byteIndex = i * 2;
                // 大端序：高字节在前，低字节在后
                registers[i] = (ushort)((bigEndianBytes[byteIndex] << 8) | bigEndianBytes[byteIndex + 1]);
            }

            return registers;
        }
        #endregion
    }
}

