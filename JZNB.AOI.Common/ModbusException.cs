using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Common
{
    // Modbus异常代码
    public enum ModbusExceptionCode : byte
    {
        IllegalFunction = 0x01,
        IllegalDataAddress = 0x02,
        IllegalDataValue = 0x03,
        SlaveDeviceFailure = 0x04,
        Acknowledge = 0x05,
        SlaveDeviceBusy = 0x06,
        MemoryParityError = 0x08,
        GatewayPathUnavailable = 0x0A,
        GatewayTargetDeviceFailedToRespond = 0x0B
    }

    /// <summary>
    ///  Modbus功能码
    /// </summary>
    public enum ModbusFunctionCode : byte
    {
        ReadCoils = 0x01,
        ReadInputs = 0x02,
        ReadHoldingRegisters = 0x03,
        ReadInputRegisters = 0x04,
        WriteSingleCoil = 0x05,
        WriteSingleRegister = 0x06,
        WriteMultipleCoils = 0x0F,
        WriteMultipleRegisters = 0x10
    }

    /// <summary>
    /// Modbus异常
    /// </summary>
    public class ModbusException : Exception
    {
        public ModbusExceptionCode ExceptionCode { get; }

        public ModbusException(ModbusExceptionCode code, string message) : base(message)
        {
            ExceptionCode = code;
        }
    }

    /// <summary>
    /// Modbus CRC计算
    /// </summary>
    public static class ModbusCRC
    {
        private static readonly ushort[] crcTable = new ushort[256];

        static ModbusCRC()
        {
            ushort value;
            ushort temp;
            for (ushort i = 0; i < 256; i++)
            {
                value = 0;
                temp = i;
                for (byte j = 0; j < 8; j++)
                {
                    if (((value ^ temp) & 0x0001) != 0)
                    {
                        value = (ushort)((value >> 1) ^ 0xA001);
                    }
                    else
                    {
                        value >>= 1;
                    }
                    temp >>= 1;
                }
                crcTable[i] = value;
            }
        }

        public static ushort Calculate(byte[] data, int length)
        {
            ushort crc = 0xFFFF;

            for (int i = 0; i < length; i++)
            {
                byte index = (byte)(crc ^ data[i]);
                crc = (ushort)((crc >> 8) ^ crcTable[index]);
            }

            return crc;
        }

        public static bool Validate(byte[] data, int length)
        {
            if (length < 2) return false;

            ushort receivedCRC = (ushort)(data[length - 2] | (data[length - 1] << 8));
            ushort calculatedCRC = Calculate(data, length - 2);

            return receivedCRC == calculatedCRC;
        }
    }

    // Modbus帧构建器
    public class ModbusFrame
    {
        private readonly byte[] buffer;
        private int position;

        public ModbusFrame(int capacity = 256)
        {
            buffer = new byte[capacity];
            position = 0;
        }

        public void Reset()
        {
            position = 0;
        }

        public void AddByte(byte value)
        {
            buffer[position++] = value;
        }

        public void AddBytes(byte[] values)
        {
            Array.Copy(values, 0, buffer, position, values.Length);
            position += values.Length;
        }

        public void AddUInt16(ushort value)
        {
            // 修正：Modbus是大端序，高字节在前
            buffer[position++] = (byte)(value >> 8);   // 高字节在前
            buffer[position++] = (byte)(value & 0xFF); // 低字节在后
        }

        public void AddInt16(short value)
        {
            AddUInt16((ushort)value);
        }

        public void AddUInt32(uint value)
        {
            // 将32位值拆分为2个16位寄存器（大端序）
            AddUInt16((ushort)(value >> 16));  // 高16位
            AddUInt16((ushort)(value & 0xFFFF)); // 低16位
        }

        public void AddInt64(long value)
        {
            // 将64位值拆分为4个16位寄存器（大端序）
            byte[] bytes = BitConverter.GetBytes(value);
            for (int i = 0; i < 4; i++)
            {
                // 注意：这里需要正确处理字节序
                ushort register = (ushort)((bytes[i * 2 + 1] << 8) | bytes[i * 2]);
                AddUInt16(register);
            }
        }

        public void AddCRC()
        {
            ushort crc = ModbusCRC.Calculate(buffer, position);
            AddByte((byte)(crc & 0xFF));  // CRC低字节
            AddByte((byte)(crc >> 8));    // CRC高字节
        }

        public byte[] ToArray()
        {
            byte[] result = new byte[position];
            Array.Copy(buffer, result, position);
            return result;
        }

        public int Length => position;
    }

    // Modbus响应解析器
    public class ModbusResponse
    {
        private readonly byte[] data;
        private int position;

        public ModbusResponse(byte[] responseData)
        {
            data = responseData;
            position = 0;
        }

        public byte ReadByte()
        {
            return data[position++];
        }

        public ushort ReadUInt16()
        {
            ushort value = (ushort)((data[position] << 8) | data[position + 1]);
            position += 2;
            return value;
        }

        public byte[] ReadBytes(int count)
        {
            byte[] result = new byte[count];
            Array.Copy(data, position, result, 0, count);
            position += count;
            return result;
        }

        public bool Validate(byte expectedSlaveId, ModbusFunctionCode expectedFunction)
        {
            if (data.Length < 5) return false; // 最小响应长度

            // 检查从站ID
            if (data[0] != expectedSlaveId) return false;

            // 检查功能码
            byte functionCode = data[1];
            if (functionCode == (byte)expectedFunction + 0x80)
            {
                // 异常响应
                byte exceptionCode = data[2];
                throw new ModbusException((ModbusExceptionCode)exceptionCode,
                    $"Modbus异常: {(ModbusExceptionCode)exceptionCode}");
            }

            if (functionCode != (byte)expectedFunction) return false;

            // 检查CRC
            return ModbusCRC.Validate(data, data.Length);
        }
    }
}
