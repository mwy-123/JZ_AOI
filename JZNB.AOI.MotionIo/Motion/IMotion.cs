using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.MotionIo.Motion
{
    public interface IMotion
    {
        /// <summary>
        /// 轴号
        /// </summary>
        int AxisNum { get; }

        /// <summary>
        /// 轴名称
        /// </summary>
        string AxisName { get; }

        /// <summary>
        /// 卡名称
        /// </summary>
        string CardName { get; }

        /// <summary>
        /// 回原点缓冲区索引
        /// </summary>
        int HomeBufferIndex { get; }

        /// <summary>
        /// 是否连接
        /// </summary>
        bool IsConnected { get; }


        /// <summary>
        /// 设置编码器的数值
        /// </summary>
        /// <param name="pos">编码器位置</param>
        void SetAxisEncPos(double pos);

        /// <summary>
        /// 设置轴的命令数值
        /// </summary>
        /// <param name="pos">命令位置</param>
        void SetAxisComPos(double pos);

        /// <summary>
        /// 获取编码器数值
        /// </summary>
        /// <returns>编码器位置</returns>
        double GetAxisEncPos();

        /// <summary>
        /// 获取命令数值
        /// </summary>
        /// <returns>命令位置</returns>
        double GetAxisComPos();

        /// <summary>
        /// 获取轴的状态
        /// </summary>
        /// <returns>状态刷新是否成功</returns>
        bool RefreshAxisStatus();

        /// <summary>
        /// 设置轴的使能
        /// </summary>
        /// <param name="IsEnable">true:使能, false:失能</param>
        /// <returns>操作结果代码</returns>
        int SetServoEnable(bool IsEnable = true);

        /// <summary>
        /// 判读指定轴是否已使能
        /// </summary>
        /// <returns>是否使能</returns>
        bool CheckServoEnable();

        /// <summary>
        /// 相对运动
        /// </summary>
        /// <param name="increPos">相对移动距离</param>
        /// <param name="MoveVel">移动速度</param>
        /// <returns>操作结果代码</returns>
        int AxisRelMoveWithVel(double increPos, double MoveVel);

        /// <summary>
        /// 单轴绝对运动
        /// </summary>
        /// <param name="tarPos">目标绝对位置</param>
        /// <param name="MoveVel">移动速度</param>
        /// <returns>操作结果代码</returns>
        int AxisAbsMoveWithVel(double tarPos, double MoveVel);

        /// <summary>
        /// JOG运动
        /// </summary>
        /// <param name="vel">JOG速度</param>
        void JogMove(double vel);

        /// <summary>
        /// 轴停止
        /// </summary>
        void StopAxis();

        /// <summary>
        /// 设置高速比较并移动到目标位置
        /// </summary>
        /// <param name="plTime">脉冲宽度(建议0.05s)</param>
        /// <param name="startPos">开始比较位置</param>
        /// <param name="endPos">结束比较位置</param>
        /// <param name="interval">比较位置间隔</param>
        /// <param name="Vel">速度</param>
        /// <param name="outpuIndex">输出点(0-9)本设备是0</param>
        void SetPosComOutAndMovWiVel(double plTime, double startPos, double endPos, double interval, double Vel, int outpuIndex = 0);

        /// <summary>
        /// 设置轴的运动速度
        /// </summary>
        /// <param name="velocity">速度值</param>
        void SetVelocity(double velocity);

        /// <summary>
        /// 设置加速度
        /// </summary>
        /// <param name="v">加速度值</param>
        void SetAcceleration(double v);

        /// <summary>
        /// 设置减速度
        /// </summary>
        /// <param name="v">减速度值</param>
        void SetDeceleration(double v);

        /// <summary>
        /// 设置紧急停止减速度
        /// </summary>
        /// <param name="v">紧急停止减速度值</param>
        void SetKillDeceleration(double v);

        /// <summary>
        /// 设置曲线运动的速度
        /// </summary>
        /// <param name="v">Jerk值</param>
        void SetJerk(double v);

        /// <summary>
        /// 获取速度
        /// </summary>
        /// <returns>速度值</returns>
        double GetVelocity();

        /// <summary>
        /// 获取加速度
        /// </summary>
        /// <returns>加速度值</returns>
        double GetAcceleration();

        /// <summary>
        /// 获取减速度
        /// </summary>
        /// <returns>减速度值</returns>
        double GetDeceleration();

        /// <summary>
        /// 获取紧急停止的减速度
        /// </summary>
        /// <returns>紧急停止减速度值</returns>
        double GetKillDeceleration();

        /// <summary>
        /// 获取曲线运动的速度
        /// </summary>
        /// <returns>Jerk值</returns>
        double GetJerk();

        /// <summary>
        /// 指定轴使用指定的Buffer回原点，同时等待回原点完成
        /// </summary>
        /// <returns>回原点是否成功</returns>
        bool AxisHome();

        /// <summary>
        /// 等待轴运动完成
        /// </summary>
        /// <param name="timeout">超时时间(毫秒)</param>
        void WaitMotion(int timeout);
    }
}
