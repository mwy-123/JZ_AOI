using JZNB.AOI.Model.Light;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Globals.Light
{
    public interface ILightControl
    {
        ///<summary>
        /// 是否连接
        /// </summary>
        bool IsConnected { get; }

        /// <summary>
        /// 当前亮度值  set可以直接设置
        /// </summary>
        public int CurrentIntensity { get; set; }

        /// <summary>
        /// 当前开关状态（快捷访问）
        /// 使用Set 属性可以 设置亮度并同步到光源
        public bool CurrentIsOn { get; set; }

        /// <summary>
        /// 当前触发模式（快捷访问）
        /// 使用Set 属性可以 设置亮度并同步到光源
        /// </summary>
        public bool CurrentIsNcMode { get; set; }

        /// <summary>
        /// 光源信息
        /// </summary>
        public LightInfo LightInfo { get; set; }

        /// <summary>
        /// 打开连接
        /// </summary>
        /// <returns></returns>
        void Connect();
        /// <summary>
        /// 断开连接
        /// </summary>
        void Disconnect();
        /// <summary>
        /// 设置亮度
        /// </summary>
        /// <param name="intensity">亮度值</param>
        void SetRedLightIntensity(int intensity);
        /// <summary>
        /// 设置触发模式
        /// </summary>
        /// <param name="bInNc">是否常亮</param>
        void SetRedLightTriggerMode(bool bInNc);
        /// <summary>
        /// 设置红光开启/关闭
        /// </summary>
        /// <param name="bIsOn">是否打开</param>
        void SetRedLightSwitch(bool bIsOn);
        /// <summary>
        /// 读取亮度值
        /// </summary>
        void GetRedLightIntensity();

        /// <summary>
        /// 读取触发模式
        /// </summary>
        /// <param name="bInNc">是否常亮</param>
        void GetRedLightTriggerMode();


        /// <summary>
        /// 读取红光开启/关闭
        /// </summary>
        /// <param name="bIsOn">是否打开</param>
        void GetRedLightSwitch();

    }

}