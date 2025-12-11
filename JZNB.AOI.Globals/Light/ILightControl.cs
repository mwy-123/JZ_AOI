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