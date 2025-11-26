using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.Light
{
    public interface ILightBase : IDisposable
    {
        /// <summary>
        /// 是否连接
        /// </summary>
        bool IsConnected { get; }

        /// <summary>
        /// 控制器通道数量
        /// </summary>
        int ChannelNum { get; }

        /// <summary>
        /// 直接连接控制器
        /// </summary>
        bool Connect();

        /// <summary>
        /// 断开连接
        /// </summary>
        void Disconnect();
        /// <summary>
        /// 关闭指定通道亮度
        /// </summary>
        /// <param name="ChannelIndex"></param>
        void CloseChannel(int ChannelIndex);

        /// <summary>
        /// 设置指定通道亮度
        /// </summary>
        /// <param name="ChannelIndex"></param>
        /// <param name="LightLevel"></param>
        bool SetChannelLight(int ChannelIndex, int LightLevel);

        /// <summary>
        /// 获取光源亮度
        /// </summary>
        /// <param name="ChannelIndex">通道号</param>
        /// <returns>光源亮度,出错返回负数</returns>
        int GetChannelLight(int ChannelIndex);
    }
}
