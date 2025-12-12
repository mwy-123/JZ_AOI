using JZNB.AOI.Common;
using JZNB.AOI.Globals.Light;
using JZNB.AOI.Model.Light;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.Light
{
    /// <summary>
    /// 光源工厂 - 根据配置创建对应的光源控制器
    /// </summary>
    public static class LightFactory
    {
        /// <summary>
        /// 创建光源控制器
        /// </summary>
        /// <param name="lightInfo">光源配置</param>
        /// <returns>光源控制器实例</returns>
        public static ILightControl Create(LightInfo lightInfo)
        {
            if (lightInfo == null)
                throw new ArgumentNullException(nameof(lightInfo));

            return lightInfo.LightBrand switch
            {
                LightBrand.RedLight => new RedLightController(lightInfo),
                LightBrand.WhiteLight => new WhiteLightController(lightInfo),
                _ => throw new NotSupportedException($"不支持的光源品牌: {lightInfo.LightBrand}")
            };
        }

        /// <summary>
        /// 创建光源控制器（带初始状态）
        /// </summary>
        public static ILightControl Create(LightInfo lightInfo, LightControlInfo controlInfo)
        {
            if (lightInfo == null)
                throw new ArgumentNullException(nameof(lightInfo));

            return lightInfo.LightBrand switch
            {
                LightBrand.RedLight => new RedLightController(lightInfo, controlInfo),
                LightBrand.WhiteLight => new WhiteLightController(lightInfo, controlInfo),
                _ => throw new NotSupportedException($"不支持的光源品牌: {lightInfo.LightBrand}")
            };
        }

        /// <summary>
        /// 尝试转换为触发模式光源
        /// </summary>
        public static ITriggerModeLight? AsTriggerModeLight(ILightControl light)
        {
            return light as ITriggerModeLight;
        }

        /// <summary>
        /// 检查是否支持触发模式
        /// </summary>
        public static bool SupportsTriggerMode(ILightControl light)
        {
            return light is ITriggerModeLight;
        }
    }
}
