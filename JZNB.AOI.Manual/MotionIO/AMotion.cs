using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static JZNB.AOI.Manual.MotionIO.AMotion;

namespace JZNB.AOI.Manual.MotionIO
{
    public abstract class AMotion
    {

        public abstract bool? IsInMove();
       
        /// <summary>
        /// 轴速度
        /// </summary>
        public double AutoMoveVel { get; set; } = 50;

        public int AxisNum { get; set; }
        public string AxisName { get; set; }
        public int HomeBufferIndex { get; set; }


        public AMotion(int nAxisNo, string strAxisName, int nHomeBufferIndex)
        {
            AxisNum=nAxisNo;
            AxisName = strAxisName;
            HomeBufferIndex = nHomeBufferIndex;
        }
        /// <summary>
        /// 设置编码器的数值
        /// </summary>
        /// <param name="pos"></param>
        public abstract void SetAxisEncPos(double pos);
        /// <summary>
        /// 设置轴的命令数值
        /// </summary>
        /// <param name="pos"></param>
        public abstract void SetAxisComPos(double pos);
        /// <summary>
        /// 获取编码器数值
        /// </summary>
        /// <returns></returns>
        public abstract double GetAxisEncPos();
        /// <summary>
        /// 获取命令数值
        /// </summary>
        /// <returns></returns>
        public abstract double GetAxisComPos();
        /// <summary>
        /// 获取轴的状态
        /// </summary>
        /// <returns></returns>
        public abstract bool RefreshAxisStatus();
        /// <summary>
        /// 设置轴的使能
        /// </summary>
        /// <param name="IsEnable"></param>
        /// <returns></returns>
        public abstract int SetServoEnable(bool IsEnable = true);
        /// <summary>
        /// 判读指定轴是否已使能
        /// </summary>
        /// <returns></returns>
        public abstract bool CheckServoEnable();
        /// <summary>
        /// 相对运动
        /// </summary>
        /// <param name="increPos"></param>
        /// <returns></returns>
        public abstract int AxisRelMoveWithVel(double increPos, double MoveVel);
        /// <summary>
        /// 单轴绝对运动
        /// </summary>
        /// <param name="tarPos"></param>
        /// <param name="MoveVel"></param>
        /// <returns></returns>
        public abstract int AxisAbsMoveWithVel(double tarPos, double MoveVel);
        /// <summary>
        /// JOG运动
        /// </summary>
        /// <param name="vel"></param>
        public abstract void JogMove(double vel);
        /// <summary>
        /// 轴停止
        /// </summary>
        public abstract void StopAxis();

        /// <summary>
        /// 设置高速比较并移动到目标位置
        /// </summary>
        /// <param name="plTime">脉冲宽度(建议0.05s)</param>
        /// <param name="startPos">开始比较位置</param>
        /// <param name="endPos">结束比较位置</param>
        /// <param name="interval">比较位置间隔</param>
        /// <param name="outpuIndex">输出点(0-9)本设备是0</param>
        /// <param name="Vel">速度</param>
        public abstract void SetPosComOutAndMovWiVel(double plTime, double startPos, double endPos, double interval, double Vel, int outpuIndex = 0);
        /// <summary>
        /// 设置轴的运动速度
        /// </summary>
        /// <param name="velocity"></param>
        public abstract void SetVelocity(double velocity);
        /// <summary>
        /// 设置加速度
        /// </summary>
        /// <param name="v"></param>
        public abstract void SetAcceleration(double v);
        /// <summary>
        /// 设置减速度
        /// </summary>
        /// <param name="v"></param>
        public abstract void SetDeceleration(double v);
        /// <summary>
        /// 设置紧急停止减速度
        /// </summary>
        /// <param name="v"></param>
        public abstract void SetKillDeceleration(double v);
        /// <summary>
        /// 设置曲线运动的速度
        /// </summary>
        /// <param name="v"></param>
        public abstract void SetJerk(double v);
        /// <summary>
        /// 获取速度
        /// </summary>
        /// <returns></returns>
        public abstract double GetVelocity();
        /// <summary>
        /// 获取加速度
        /// </summary>
        /// <returns></returns>
        public abstract double GetAcceleration();
        /// <summary>
        /// 获取减速度
        /// </summary>
        /// <returns></returns>
        public abstract double GetDeceleration();
        /// <summary>
        /// 获取紧急停止的减速度
        /// </summary>
        /// <returns></returns>
        public abstract double GetKillDeceleration();
        /// <summary>
        /// 获取曲线运动的速度
        /// </summary>
        /// <returns></returns>
        public abstract double GetJerk();
        /// <summary>
        /// 指定轴使用指定的Buffer回原点，同时等待回原点完成
        /// </summary>
        /// <returns></returns>
        public abstract bool AxisHome();
        /// <summary>
        /// 等待轴运动完成
        /// </summary>
        /// <returns></returns>
        public abstract void WaitMotion(int timeout);
    }
}
