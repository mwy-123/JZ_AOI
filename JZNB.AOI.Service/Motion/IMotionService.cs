
using JZNB.AOI.Model.Base;
using JZNB.AOI.Model.DbModel.Base;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.Motion
{
    public interface IMotionService
    {


        MotionAxis? AxisX { get; set; }
        MotionAxis? AxisY { get; set; }
        MotionAxis? AxisZ { get; set; }
        MotionAxis? AxisR { get; set; }
        /// <summary>
        /// 是否连接
        /// </summary>
        public bool IsConnected { get; }

        /// <summary>
        /// 连接
        /// </summary>
        /// <param name="ip">IP</param>
        /// <param name="port">端口号</param>
        bool Connect(string ip, int port);

        /// <summary>
        /// 断开
        /// </summary>
        void Disconnect();

        /// <summary>
        /// 读取指定卡的输入位状态
        /// </summary>
        /// <param name="nCardID">卡索引</param>
        /// <param name="nBit">IO位</param>
        /// <returns></returns>
        bool ReadInputBit(int nCardID, int nBit);

        /// <summary>
        /// 读取指定卡的输出位状态
        /// </summary>
        /// <param name="nCardID">卡索引</param>
        /// <param name="nBit">IO位</param>
        /// <returns></returns>
        bool ReadOutputBit(int nCardID, int nBit);


        /// <summary>
        /// 设置单个输出点
        /// </summary>
        /// <param name="nCardID">卡索引</param>
        /// <param name="nBit">IO位</param>
        /// <param name="bValue">写入值</param>
        /// <returns></returns>
        bool WriteOutputBit(int nCardID, int nBit, bool bValue);


        /// <summary>
        /// 所有轴归零
        /// </summary>
        /// <returns></returns>
        bool HomeAllAxises();

        /// <summary>
        /// 设置轴信息和运动参数
        /// </summary>
        /// <param name="axisX"></param>
        /// <param name="axisY"></param>
        /// <param name="axisZ"></param>
        /// <param name="axisT"></param>
        /// <param name="motionInfo"></param>
        void SetAllAxises(MotionAxis axisX, MotionAxis axisY, MotionAxis axisZ, MotionAxis axisT, MotionParam motionInfo);


        /// <summary>
        /// X,Y,Z,R走动
        /// </summary>
        /// <param name="pos">位置信息</param>
        /// <returns></returns>
        bool GoToPosition(PositionInfo pos);

    }
}
