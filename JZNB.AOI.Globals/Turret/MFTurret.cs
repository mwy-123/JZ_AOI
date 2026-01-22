using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Model.Turret;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Globals.Turret
{
    public class MFTurret
    {
        // 控制命令枚举
        private enum eControlCommand : ushort
        {
            Enable = 0x0000,           // 使能
            Free = 0x0004,             // 脱机
            Pause = 0x0008,            // 暂停
            Reset = 0x0001,            // 保存并重启
            FactoryReset = 0x0002,     // 恢复出厂设置
            SetZero = 0x0100,          // 当前位置置零
            SetZeroInHalf = 0x0200,    // 位置一半处置零
            GoHomeLow = 0x0010,        // 向低位归零
            GoHomeHigh = 0x0020,       // 向高位归零
            ClearDataLost = 0x0040     // 清除数据丢失标志
        }
        private ComLinkHelper? _comLink;
        private ModbusHelper? _modbusHelper;
        private int PulseLength = 384;

        public bool IsConnected
        {
            get
            {
                if (_comLink == null) return false;
                return _comLink!.IsOpen;
            }
        }

        public TurretConfig? TurretConfig { get; set; }

        public MFTurret(TurretConfig turretConfig)
        {
            TurretConfig = turretConfig;
        }

        public bool Connect()
        {

            _comLink = new ComLinkHelper(TurretConfig!.SerialPort, TurretConfig.SerialPortBaudRate, TurretConfig.SerialPortDataBits, TurretConfig.SerialPortParity,
                TurretConfig.SerialPortStopBits, TurretConfig.SerialPortHandshake);
            _modbusHelper = new ModbusHelper(_comLink);
            bool b = _comLink.Open();
            SetAxisParam(TurretConfig);
            return b;
        }

        public void Disconnect()
        {
            if (_comLink!.IsOpen)
                _comLink.Close();
        }

        public bool Enable() => SendControlCommand(eControlCommand.Enable);

        public bool Free() => SendControlCommand(eControlCommand.Free);

        public bool Home()
        {
            if (!SetVelocityFilter(1000)) return false;
            Thread.Sleep(100);
            if (!GoHomeHigh()) return false;
            if (!WaitMove()) return false;
            if (!MoveRelative(-5000)) return false;
            Thread.Sleep(100);
            if (!SetVelocityFilter(10)) return false;
            if (!GoHomeHigh()) return false;
            if (!WaitMove(60000)) return false;
            if (!SetZero()) return false;
            return true;
        }

        public bool MoveAbsolute(long position)
        {
            if (!IsConnected) return false;
            try
            {
                if (position > TurretConfig!.PositiveSoftLimit || position < TurretConfig.NegativeSoftLimit)
                {
                    LogService.Instance.Warn($"{TurretConfig.Name}运动越界，目标位置：{position}，软极限范围：[{TurretConfig!.PositiveSoftLimit}, {TurretConfig.NegativeSoftLimit}]", "MFTurret");
                    return false;
                }

                long lPosition = position * PulseLength;
                var registers = _modbusHelper!.Int64ToRegisters(lPosition);
                _modbusHelper.WriteMultipleRegisters(0x0024, registers);
                WaitMove();
                LogService.Instance.Info($"移动到绝对位置: {position}");
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Info($"绝对移动失败: {ex.Message}");
                return false;
            }
        }

        public bool MoveRelative(long position)
        {
            if (!IsConnected) return false;
            try
            {
                long currentPosition = ReadPosition();
                long targetPosition = currentPosition + position;
                MoveAbsolute(targetPosition);
                LogService.Instance.Info($"相对移动: {position}, 目标位置: {targetPosition}");
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"相对移动失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 运动到指定的镜头
        /// </summary>
        /// <param name="position"></param>
        /// <returns></returns>
        public bool MoveDesignateLens(Magnification magnification)
        {
            if (!IsConnected) return false;
            try
            {
                long pos = TurretConfig!.LensList.FirstOrDefault(e => e.Magnification == magnification)!.Pos;
                if (!MoveAbsolute(pos))
                    return false;
                TurretConfig.CurrentLensIndex = magnification;
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"运动到指定的镜头失败: {ex.Message}");
                return false;
            }
        }


        public bool Pause() => SendControlCommand(eControlCommand.Pause);

        public long ReadPosition()
        {
            if (!IsConnected) return 0;
            try
            {
                var registers = _modbusHelper!.ReadHoldingRegisters(0x0020, 4);
                return _modbusHelper.RegistersToInt64(registers) / PulseLength;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"读取位置失败: {ex.Message}");
                throw;
            }
        }

        public bool SetAxisParam(TurretConfig param)
        {
            try
            {
                SetVelocityFilter(10);
                SetStartVelocity(100);
                SetVelocity((ushort)param.VelocitySet);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"设置参数失败: {ex.Message}");
                return false;
            }
        }

        public bool SetZero() => SendControlCommand(eControlCommand.SetZero);






        /// <summary>
        /// 向正向运动
        /// </summary>
        private bool GoHomeHigh() => SendControlCommand(eControlCommand.GoHomeHigh);

        // 发送控制命令
        private bool SendControlCommand(eControlCommand command)
        {
            if (!IsConnected) return false;
            try
            {
                _modbusHelper!.WriteSingleRegister(0x0000, (ushort)command);
                LogService.Instance.Info($"发送控制命令: {command}");
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"控制命令失败 [{command}]: {ex.Message}");
                return false;
            }
        }
        /// <summary>
        ///  设置回零速度
        /// </summary>
        /// <param name="filterValue"></param>
        private bool SetVelocityFilter(ushort filterValue)
        {
            try
            {
                _modbusHelper!.WriteSingleRegister(0x0046, filterValue);
                LogService.Instance.Info($"设置速度滤波器: {filterValue}");
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Info($"设置速度滤波器失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 设置运行速度
        /// </summary>
        /// <param name="rpm"></param>
        private bool SetVelocity(double rpm)
        {
            try
            {
                ushort value = (ushort)((rpm * 16) / 5);
                _modbusHelper!.WriteSingleRegister(0x0040, value);
                LogService.Instance.Info($"设置运行速度: {rpm:F1}rpm");
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Info($"设置速度失败: {ex.Message}");
                return false;
            }
        }
        /// <summary>
        /// 设置启动速度
        /// </summary>
        /// <param name="rpm"></param>
        private bool SetStartVelocity(double rpm)
        {
            try
            {
                ushort value = (ushort)((rpm * 16) / 5);
                _modbusHelper!.WriteSingleRegister(0x0041, value);
                LogService.Instance.Info($"设置启动速度: {rpm:F1}rpm");
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Info($"设置启动速度失败: {ex.Message}");
                return false;
            }
        }
        /// <summary>
        /// 等待运动完成
        /// </summary>
        private bool WaitMove(int timeout = 10000)
        {
            int tick = Environment.TickCount;
            while (Environment.TickCount - tick < timeout)
            {
                bool bIsMove = Math.Abs(ReadPositionSet() - ReadPosition()) < 2;
                if (bIsMove && ReadSpeed() == 0)
                    return true;
                Thread.Sleep(50);
            }
            LogService.Instance.Warn("转塔运动失败");
            return false;
        }
        /// <summary>
        /// 读取目标位置
        /// </summary>
        /// <returns></returns>
        private long ReadPositionSet()
        {
            if (!IsConnected) return 0;
            try
            {
                var registers = _modbusHelper!.ReadHoldingRegisters(0x0024, 4);
                return _modbusHelper.RegistersToInt64(registers) / PulseLength;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"读取目标位置失败: {ex.Message}");
                throw;
            }
        }
        /// <summary>
        /// 读取实时速度
        /// </summary>
        /// <returns></returns>
        private double ReadSpeed()
        {
            if (!IsConnected) return 0;
            try
            {
                var registers = _modbusHelper!.ReadInputRegisters(0x0045, 1);
                short speedReg = (short)registers[0];
                // 简化速度计算: RSpeed = (Vel * 5) / 16
                return Math.Abs(speedReg * 0.3125);
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"读取速度失败: {ex.Message}");
                return 0;
            }
        }
    }
}
