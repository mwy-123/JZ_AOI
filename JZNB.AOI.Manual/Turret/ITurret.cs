using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Manual.Turret
{
    public interface ITurret
    {
        /// <summary>
        /// 是否连接
        /// </summary>
        bool IsConnected { get; }


        //SerialPort SerialPort { get; set; }

        /// <summary>
        /// 转塔参数信息
        /// </summary>
        TurretParam turretParam { get; set; }
        /// <summary>
        /// 连接硬件
        /// </summary>
        bool Connect();

        /// <summary>
        /// 断开连接硬件
        /// </summary>
        void Disconnect();


        /// <summary>
        /// 重新连接硬件(适用于硬件连接界面的方法)
        /// </summary>
        bool Reconnect(string newPortName);

        /// <summary>
        /// 转塔移动到指定位置
        /// </summary>
        /// <param name="chIndex">位置索引</param>
        /// <returns>true表示转动位置成功，false表示转动位置失败</returns>
        bool ExchangePos(int chIndex);

        /// <summary>
        /// 停止移动
        /// </summary>
        void Stop();

        /// <summary>
        /// 获取当前位置
        /// </summary>
        /// <returns>-1,读取错误，0表示正在旋转 其他数值表示当前位置索引</returns>
        int GetCurPosIndex();

        /// <summary>
        /// 获取转塔当前的物镜信息
        /// </summary>
        /// <returns>当前物镜信息，为null表示读取错误或者转塔正在旋转</returns>
        TurretLensInfo GetCurrentLens();

        /// <summary>
        /// 切换转塔的物镜
        /// </summary>
        /// <param name="lensID">物镜ID</param>
        /// <returns></returns>
        bool ExchangeLens(string lensID);
        /// <summary>
        /// 缩回。某些镜头可以缩回，用完就调用缩回
        /// </summary>
        /// <param name="lensID"></param>
        /// <returns></returns>
        bool WithdrawLens();


        TurretLensInfo GetLensInfo(int lengIndex);

        Func<bool> CheckEquipmentSafetyAct { get; set; }

        event EventHandler<string> UpdataTurretPosIndex;
    }
}
