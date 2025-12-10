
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
        bool Connect(string ip, int port=0);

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
        /// 读取指定卡的全部输入位状态
        /// </summary>
        /// <param name="nCardID">卡索引</param>
        /// <param name="nBit">IO位</param>
        /// <returns></returns>
        int ReadAllInputBit(int nCardID);

        /// <summary>
        /// 读取指定卡的全部输出位状态
        /// </summary>
        /// <param name="nCardID">卡索引</param>
        /// <param name="nBit">IO位</param>
        /// <returns></returns>
        int ReadAllOutputBit(int nCardID);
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
        /// <param name="axisR"></param>
        void SetAllAxises(MotionAxis axisX, MotionAxis axisY, MotionAxis axisZ, MotionAxis axisR);


        /// <summary>
        /// X,Y,Z,R走动
        /// </summary>
        /// <param name="pos">位置信息</param>
        /// <returns></returns>
        bool GoToPosition(PositionInfo pos);

        /// <summary>
        /// 顶ping气缸
        /// </summary>
        /// <param name="value">true：朝上 fasle：朝下</param>
        /// <returns>是否执行成功</returns>
        bool SetPinCylinderUp(bool value);


    }
}
