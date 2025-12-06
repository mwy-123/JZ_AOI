using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Turret;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Intrinsics.Arm;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.Turret
{
    public class MFTurretService : ITurretService
    {
        ///// <summary>
        ///// 转塔参数
        ///// </summary>
        //public TurretParam m_TurretParam => TurretMgr.Instance.GetTurretParam(brand);

        ///// <summary>
        ///// 连接
        ///// </summary>
        ///// <returns></returns>
        //public bool Connect() => TurretMgr.Instance.Connect(brand);


        ///// <summary>
        ///// 断开
        ///// </summary>
        //public void Disconnect() => TurretMgr.Instance.Disconnect(brand);

        ///// <summary>
        ///// 使能
        ///// </summary>
        //public void Enable() => TurretMgr.Instance.Enable(brand);

        ///// <summary>
        ///// 脱机
        ///// </summary>
        //public void Free() => TurretMgr.Instance.Free(brand);
        ///// <summary>
        ///// 暂停
        ///// </summary>
        //public void Pause() => TurretMgr.Instance.Pause(brand);

        ///// <summary>
        ///// 向正向运动
        ///// </summary>
        //public void GoHomeHigh() => TurretMgr.Instance.GoHomeHigh(brand);

        ///// <summary>
        ///// 当前位置清零
        ///// </summary>
        //public void SetZero() => TurretMgr.Instance.SetZero(brand);

        ///// <summary>
        ///// 自定义回零
        ///// </summary>
        //public void GoHome() => TurretMgr.Instance.GoHome(brand);

        ///// <summary>
        ///// 相对运动
        ///// </summary>
        ///// <param name="position"></param>
        //public void MoveRelative(long position) => TurretMgr.Instance.MoveRelative(brand, position);

        ///// <summary>
        ///// 绝对运动
        ///// </summary>
        ///// <param name="position"></param>
        //public void MoveAbsolute(long position) => TurretMgr.Instance.MoveAbsolute(brand, position);


        ///// <summary>
        ///// 读取错误码
        ///// </summary>
        ///// <returns></returns>
        //public ushort ReadErrorCode() => TurretMgr.Instance.ReadErrorCode(brand);

        ///// <summary>
        ///// 读取实时位置
        ///// </summary>
        ///// <returns></returns>
        //public long ReadPosition() => TurretMgr.Instance.ReadPosition(brand);
        ///// <summary>
        ///// 读取目标位置
        ///// </summary>
        ///// <returns></returns>
        //public long ReadPositionSet() => TurretMgr.Instance.ReadPositionSet(brand);
        ///// <summary>
        ///// 读取实时速度
        ///// </summary>
        ///// <returns></returns>
        //public double ReadSpeed() => TurretMgr.Instance.ReadSpeed(brand);

        ///// <summary>
        ///// 设置启动速度
        ///// </summary>
        ///// <param name="rpm"></param>
        //public void SetStartVelocity(double rpm) => TurretMgr.Instance.SetStartVelocity(brand, rpm);
        ///// <summary>
        /////  设置回零速度
        ///// </summary>
        ///// <param name="filterValue"></param>
        //public void SetVelocityFilter(ushort filterValue) => TurretMgr.Instance.SetVelocityFilter(brand, filterValue);

        ///// <summary>
        ///// 设置运行速度
        ///// </summary>
        ///// <param name="rpm"></param>
        //public void SetVelocity(double rpm) => TurretMgr.Instance.SetVelocity(brand, rpm);
        ///// <summary>
        ///// 等待运动完成
        ///// </summary>
        //public void WaitMove() => TurretMgr.Instance.WaitMove(brand);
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
        private ComLinkHelper _comLink;
        private ModbusHelper _modbusHelper;
        private TurretParam m_TurretParam { get; set; }

        public bool IsConnected => _comLink.IsOpen;
       

        public bool Connect(TurretParam param)
        {
            m_TurretParam = param;
            _comLink = new ComLinkHelper(m_TurretParam.PortId, m_TurretParam.BaudRate, m_TurretParam.DataBits, m_TurretParam._Parity, m_TurretParam._StopBits,
                m_TurretParam._Handshake, m_TurretParam.TimeOut, m_TurretParam.BufferSize, m_TurretParam.LineFlag);

            _modbusHelper = new ModbusHelper(_comLink, param.DeviceAddress);

            return _comLink.Open();

        }

        public void Disconnect()
        {
            if (_comLink.IsOpen)
                _comLink.Close();
        }

        public void Enable() => SendControlCommand(eControlCommand.Enable);

        public void Free() => SendControlCommand(eControlCommand.Free);

        public void Home()
        {
            SetVelocityFilter(1000);
            Thread.Sleep(100);
            GoHomeHigh();
            WaitMove();
            MoveRelative(-10000);
            Thread.Sleep(100);
            SetVelocityFilter(5);
            GoHomeHigh();
            WaitMove();
            SetZero();
        }

        public void MoveAbsolute(long position)
        {
            if (!IsConnected) return;
            try
            {
                long lPosition = position * m_TurretParam.PulseLength;
                var registers = _modbusHelper.Int64ToRegisters(lPosition);
                _modbusHelper.WriteMultipleRegisters(0x0024, registers);
                WaitMove();
                LogService.Instance.Info($"移动到绝对位置: {position}");
            }
            catch (Exception ex)
            {
                LogService.Instance.Info($"绝对移动失败: {ex.Message}");
            }
        }

        public void MoveRelative(long position)
        {
            if (!IsConnected) return;
            try
            {
                long currentPosition = ReadPosition();
                long targetPosition = currentPosition + position;
                MoveAbsolute(targetPosition);
                LogService.Instance.Info($"相对移动: {position}, 目标位置: {targetPosition}");
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"相对移动失败: {ex.Message}");
            }
        }

        public void Pause() => SendControlCommand(eControlCommand.Pause);

        public long ReadPosition()
        {
            if (!IsConnected) return 0;
            try
            {
                var registers = _modbusHelper.ReadHoldingRegisters(0x0020, 4);
                return _modbusHelper.RegistersToInt64(registers) / m_TurretParam.PulseLength;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"读取位置失败: {ex.Message}");
                return 0;
            }
        }

        public bool SetAxisParam(TurretParam param)
        {
            try
            {
                SetVelocityFilter((ushort)param.HomeVelocity);
                SetVelocity((ushort)param.VelocitySet);
                SetStartVelocity((ushort)param.StartVelocity);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"设置参数失败: {ex.Message}");
                return false;
            }
        }

        public void SetZero() => SendControlCommand(eControlCommand.SetZero);


        /// <summary>
        /// 向正向运动
        /// </summary>
        private void GoHomeHigh() => SendControlCommand(eControlCommand.GoHomeHigh);
        // 发送控制命令
        private void SendControlCommand(eControlCommand command)
        {
            if (!IsConnected) return;
            try
            {
                _modbusHelper.WriteSingleRegister(0x0000, (ushort)command);
                LogService.Instance.Info($"发送控制命令: {command}");
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"控制命令失败 [{command}]: {ex.Message}");
                throw;
            }
        }
        /// <summary>
        ///  设置回零速度
        /// </summary>
        /// <param name="filterValue"></param>
        private void SetVelocityFilter(ushort filterValue)
        {
            try
            {
                _modbusHelper.WriteSingleRegister(0x0046, filterValue);
                LogService.Instance.Info($"设置速度滤波器: {filterValue}");
            }
            catch (Exception ex)
            {
                LogService.Instance.Info($"设置速度滤波器失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 设置运行速度
        /// </summary>
        /// <param name="rpm"></param>
        private void SetVelocity(double rpm)
        {
            try
            {
                ushort value = (ushort)((rpm * 16) / 5);
                _modbusHelper.WriteSingleRegister(0x0040, value);
                LogService.Instance.Info($"设置运行速度: {rpm:F1}rpm");
            }
            catch (Exception ex)
            {
                LogService.Instance.Info($"设置速度失败: {ex.Message}");
            }
        }
        /// <summary>
        /// 设置启动速度
        /// </summary>
        /// <param name="rpm"></param>
        public void SetStartVelocity(double rpm)
        {
            try
            {
                ushort value = (ushort)((rpm * 16) / 5);
                _modbusHelper.WriteSingleRegister(0x0041, value);
                LogService.Instance.Info($"设置启动速度: {rpm:F1}rpm");
            }
            catch (Exception ex)
            {
                LogService.Instance.Info($"设置启动速度失败: {ex.Message}");
            }
        }
        /// <summary>
        /// 等待运动完成
        /// </summary>
        private void WaitMove()
        {
            int tick = Environment.TickCount;
            while (Environment.TickCount - tick < 10000)
            {
                bool bIsMove = Math.Abs(ReadPositionSet() - ReadPosition()) < 2;
                if (bIsMove && ReadSpeed() == 0)
                    return;
                Thread.Sleep(50);
            }
            LogService.Instance.Warn("转塔运动失败");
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
                var registers = _modbusHelper.ReadHoldingRegisters(0x0024, 4);
                return _modbusHelper.RegistersToInt64(registers) / m_TurretParam.PulseLength;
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
                var registers = _modbusHelper.ReadInputRegisters(0x0045, 1);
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
