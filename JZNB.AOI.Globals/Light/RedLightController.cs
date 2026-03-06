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
    /// 红光光源控制器 - 支持触发模式
    /// </summary>
    public class RedLightController : LightControlBase, ITriggerModeLight
    {
        #region 私有字段

        private ushort _curFunctionCode = 0x0000;

        #endregion

        #region 属性

        public override LightBrand Brand => LightBrand.RedLight;

        public bool CurrentIsNcMode
        {
            get => _lightControlInfo.IsInNcMode;
            set
            {
                if (_lightControlInfo.IsInNcMode != value)
                {
                    _lightControlInfo.IsInNcMode = value;
                    SetTriggerMode(value);
                }
            }
        }

        #endregion

        #region 事件

        public event Action<bool>? OnTriggerModeChanged;

        #endregion

        #region 构造函数

        public RedLightController(LightInfo lightInfo) : base(lightInfo) { }

        public RedLightController(LightInfo lightInfo, LightControlInfo controlInfo)
            : base(lightInfo, controlInfo) { }

        #endregion

        #region ILightControl 实现

        public override void SetIntensity(int intensity)
        {
            if (!LightInfo.Enable) return;

            intensity = Math.Clamp(intensity, LightInfo.MinIntensity, LightInfo.MaxIntensity);

            var frame = new ModbusFrame();
            frame.AddByte(LightInfo.SlaveId);
            frame.AddByte((byte)ModbusFunctionCode.WriteSingleRegister);
            frame.AddUInt16((ushort)LightFunctionCode.Intensity);
            frame.AddUInt16((ushort)intensity);
            frame.AddByte(0x00);
            frame.AddCRC();
            LogService.Instance.Info($"设置亮度: {intensity}", ModuleName);
            SendBytes(frame.ToArray());
        }

        public override int GetIntensity()
        {
            if (!LightInfo.Enable) return _lightControlInfo.Intensity;

            var frame = new ModbusFrame();
            frame.AddByte(LightInfo.SlaveId);
            frame.AddByte((byte)ModbusFunctionCode.ReadHoldingRegisters);
            frame.AddUInt16((ushort)LightFunctionCode.Intensity);
            frame.AddUInt16(0x01);
            frame.AddCRC();

            _curFunctionCode = (ushort)LightFunctionCode.Intensity;
            SendBytes(frame.ToArray());

            return _lightControlInfo.Intensity;
        }

        public override void SetSwitch(bool isOn)
        {
            if (!LightInfo.Enable) return;

            var frame = new ModbusFrame();
            frame.AddByte(LightInfo.SlaveId);
            frame.AddByte((byte)ModbusFunctionCode.WriteSingleRegister);
            frame.AddUInt16((ushort)LightFunctionCode.LightSwitch);
            frame.AddUInt16((ushort)(isOn ? 0x01 : 0x00));
            frame.AddByte(0x00);
            frame.AddCRC();

            LogService.Instance.Info($"设置开关: {(isOn ? "开" : "关")}", ModuleName);
            SendBytes(frame.ToArray());
        }

        public override bool GetSwitch()
        {
            if (!LightInfo.Enable) return _lightControlInfo.IsOn;

            var frame = new ModbusFrame();
            frame.AddByte(LightInfo.SlaveId);
            frame.AddByte((byte)ModbusFunctionCode.ReadHoldingRegisters);
            frame.AddUInt16((ushort)LightFunctionCode.LightSwitch);
            frame.AddUInt16(0x01);
            frame.AddCRC();

            _curFunctionCode = (ushort)LightFunctionCode.LightSwitch;
            SendBytes(frame.ToArray());

            return _lightControlInfo.IsOn;
        }

        #endregion

        #region ITriggerModeLight 实现

        public void SetTriggerMode(bool isNcMode)
        {
            if (!LightInfo.Enable) return;

            var frame = new ModbusFrame();
            frame.AddByte(LightInfo.SlaveId);
            frame.AddByte((byte)ModbusFunctionCode.WriteSingleRegister);
            frame.AddUInt16((ushort)LightFunctionCode.TriggerMode);
            frame.AddUInt16((ushort)(isNcMode ? 0x00 : 0x02));
            frame.AddByte(0x00);
            frame.AddCRC();

            LogService.Instance.Info($"设置触发模式: {(isNcMode ? "常亮" : "触发")}", ModuleName);
            SendBytes(frame.ToArray());
        }

        public bool GetTriggerMode()
        {
            if (!LightInfo.Enable) return _lightControlInfo.IsInNcMode;

            var frame = new ModbusFrame();
            frame.AddByte(LightInfo.SlaveId);
            frame.AddByte((byte)ModbusFunctionCode.ReadHoldingRegisters);
            frame.AddUInt16((ushort)LightFunctionCode.TriggerMode);
            frame.AddUInt16(0x01);
            frame.AddCRC();

            _curFunctionCode = (ushort)LightFunctionCode.TriggerMode;
            SendBytes(frame.ToArray());

            return _lightControlInfo.IsInNcMode;
        }

        #endregion

        #region 状态刷新

        public override void RefreshStatus()
        {
            base.RefreshStatus();
            Thread.Sleep(200);
            GetTriggerMode();
        }

        public override void ApplySettings()
        {
            if (!LightInfo.Enable) return;

            lock (_statusLock)
            {
                SetTriggerMode(_lightControlInfo.IsInNcMode);
                Thread.Sleep(150);
                SetIntensity(_lightControlInfo.Intensity);
                Thread.Sleep(150);
                SetSwitch(_lightControlInfo.IsOn);
            }

            LogService.Instance.Info($"设置已应用 - 亮度:{_lightControlInfo.Intensity}, " +
                $"模式:{(_lightControlInfo.IsInNcMode ? "常亮" : "触发")}, " +
                $"开关:{(_lightControlInfo.IsOn ? "开" : "关")}", ModuleName);
        }


        public override string GetStatusSummary()
        {
            lock (_statusLock)
            {
                return $"亮度:{_lightControlInfo.Intensity}, " +
                       $"开关:{(_lightControlInfo.IsOn ? "开" : "关")}, " +
                       $"模式:{(_lightControlInfo.IsInNcMode ? "常亮" : "触发")}";
            }
        }
        #endregion

        #region 消息解析

        protected override void ProcessMessage(byte[] message)
        {
            LogService.Instance.Debug($"收到: {BitConverter.ToString(message)}", ModuleName);

            if (message.Length < 5) return;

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
                                //_lightControlInfo.Intensity = value;
                                statusChanged = true;
                                RaiseIntensityChanged(value);
                            }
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
                            }
                        }
                        break;
                }
            }

            if (statusChanged)
            {
                RaiseStatusChanged();
            }

            _curFunctionCode = 0x0000;
        }

        #endregion
    }
}