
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
        /// 伺服使能
        /// </summary>
        /// <param name="enable">true:使能, false:失能</param>
        bool Enable(int axis, bool enable, int timeout=3000);

        /// <summary>
        /// 获取当前轴位置
        /// </summary>
        /// <returns>当前位置</returns>
        double GetPosition(int axis);

        /// <summary>
        /// 绝对位置移动
        /// </summary>
        /// <param name="pos">目标位置(mm)</param>
        /// <returns>是否成功</returns>
        bool MoveAbsolute(int axis, double pos);

        /// <summary>
        /// 相对位置移动
        /// </summary>
        /// <param name="pos">移动增量(mm)</param>
        /// <returns>是否成功</returns>
        bool MoveRelative(int axis, double pos);

        /// <summary>
        /// JOG运动
        /// </summary>
        /// <param name="axis">轴号</param>
        /// <param name="dir">方向 true为正</param>
        /// <returns>是否成功</returns>
        bool MoveJog(int axis,bool dir);

        /// <summary>
        /// 回原点
        /// </summary>
        /// <param name="axis">轴号</param>
        /// <returns>是否成功</returns>
        bool Home(int axis, int timeout=10000);

        /// <summary>
        /// 停止运动
        /// </summary>
        void Stop(int axis);

        /// <summary>
        /// 所有轴运动到点位，Z轴先运动到安全点（绝对的运动）
        /// </summary>
        /// <param name="pt">点位</param>
        /// <param name="nLimitZ">Z轴先运动点位</param>
        void AxisJumpTo(PointInfo point, double nLimitZ);
        /// <summary>
        /// 所有轴一起直接运动到点
        /// </summary>
        /// <param name="point"></param>
        void AxisGoTo(PointInfo point);

        /// <summary>
        /// 获取轴的状态
        /// </summary>
        /// <returns>状态刷新是否成功</returns>
        long GetAxisState(int axis);
        /// <summary>
        /// 判读指定轴是否已使能
        /// </summary>
        /// <returns>是否使能</returns>
        bool CheckServoEnable(int axis);

        /// <summary>
        /// 设置轴参数
        /// </summary>
        /// <param name="axis"></param>
        /// <param name="axisParams"></param>
        /// <returns></returns>
        bool SetAxisParam(int axis, MotionInfo info);

    }
}
