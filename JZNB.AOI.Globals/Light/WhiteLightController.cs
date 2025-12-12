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
    /// <summary>
    /// 白光光源控制器 - 简单ASCII协议
    /// </summary>
    public class WhiteLightController : LightControlBase
    {
        #region 属性

        public override LightBrand Brand => LightBrand.WhiteLight;

        /// <summary>
        /// 白光不支持触发模式
        /// </summary>
        public override bool CurrentIsOn
        {
            get => _lightControlInfo.IsOn;
            set
            {
                if (_lightControlInfo.IsOn != value)
                {
                    _lightControlInfo.IsOn = value;
                    SetSwitch(value);
                }
            }
        }

        #endregion

        #region 构造函数

        public WhiteLightController(LightInfo lightInfo) : base(lightInfo) { }

        public WhiteLightController(LightInfo lightInfo, LightControlInfo controlInfo)
            : base(lightInfo, controlInfo) { }

        #endregion

        #region ILightControl 实现

        public override void SetIntensity(int intensity)
        {
            if (!LightInfo.Enable) return;

            // 白光范围是 0-1024
            intensity = Math.Clamp(intensity, 0, 1024);

            string intensityStr = intensity.ToString("D4");
            string command = $"@00F{intensityStr}\r\n";

            LogService.Instance.Info($"设置亮度: {intensity}", ModuleName);
            SendString(command);
        }

        public override int GetIntensity()
        {
            // 白光可能不支持读取，直接返回缓存值
            return _lightControlInfo.Intensity;
        }

        public override void SetSwitch(bool isOn)
        {
            if (!LightInfo.Enable) return;

            string command = isOn ? "@00L1\r\n" : "@00L0\r\n";

            LogService.Instance.Info($"设置开关: {(isOn ? "开" : "关")}", ModuleName);
            SendString(command);
        }

        public override bool GetSwitch()
        {
            // 白光可能不支持读取，直接返回缓存值
            return _lightControlInfo.IsOn;
        }

        #endregion

        #region 消息解析

        protected override void ProcessMessage(byte[] message)
        {
            string response = Encoding.ASCII.GetString(message);
            LogService.Instance.Debug($"收到: {response}", ModuleName);

            // 解析白光响应
            // 根据实际协议进行解析
            if (response.StartsWith("@00OK"))
            {
                LogService.Instance.Info("命令执行成功", ModuleName);
            }
            else if (response.StartsWith("@00ERR"))
            {
                LogService.Instance.Warn($"命令执行失败: {response}", ModuleName);
            }
        }

        #endregion   
    }
}
