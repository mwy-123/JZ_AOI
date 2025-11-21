using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace JZNB.AOI.Manual.MotionIO
{
    /// <summary>
    /// 轴管理类
    /// </summary>
    public class AxisMgr
    {
        #region 单例
        private static AxisMgr _manager = new AxisMgr();
        public static AxisMgr GetHandler()
        {
            return _manager;
        }
        #endregion
        /// <summary>
        /// 轴号数组
        /// </summary>
        public Dictionary<int, AxisClass> m_dictAxis = new Dictionary<int, AxisClass>();

        /// <summary>
        /// 轴名称
        /// </summary>
        public Dictionary<int, string> dicAxisName = new Dictionary<int, string>();
        /// <summary>
        /// 获取轴对象
        /// </summary>
        /// <param name="nAxisNo">轴号</param>
        /// <returns></returns>
        public AxisClass GetAxis(int nAxisNo)
        {
            AxisClass ax = null;
            if (nAxisNo < 0 || !m_dictAxis.TryGetValue(nAxisNo, out ax))
            {
                string text = string.Format("不存在轴 {0}， 请确认配置是否正确", nAxisNo);
                // MessageBox.Show(text);
                return null;
            }
            return ax;
        }
        public void AddAxis(int nAxisNo)
        {
            AxisClass axis = new AxisClass(nAxisNo);
            m_dictAxis.Add(nAxisNo, axis);

        }
    }
    public class AxisClass
    {
        bool m_nInit = false;
        string m_strAxisName = "";
        public int m_nAxisNo = -1;
        
        public AxisClass(int nAxisNo)
        {
            m_nAxisNo = nAxisNo;
        }
        /// <summary>
        /// 伺服使能
        /// </summary>
        /// <param name="bServoOn">使能或断使能</param>
        public void AxisEnable(bool bServoOn)
        {
            MotionMgr.GetHandler().SetServoEnable(m_nAxisNo, bServoOn);

        }
        /// <summary>
        /// 获取当前轴位置
        /// </summary>
        /// <returns></returns>
        public double GetAxisPos()
        {
            return MotionMgr.GetHandler().GetAxisEncPos(m_nAxisNo);
        }
        /// <summary>
        /// 绝对位置移动,以脉冲位置移动
        /// </summary>
        /// <param name="nAxisNo"></param>
        /// <param name="nPos">目标点位单位mm</param>
        /// <param name="nSpeed">速度，运行速度不受系统影响，单位mm/s</param>
        /// <param name="isAuto">自动运行</param>
        /// <returns></returns>
        public bool AbsMoveWithCfg(double nPos, double nSpeed, bool wait = true)//按照自定义速度，不受系统影响
        {
            if (!IsAxisMotionSafe())
            {
                MessageBox.Show("轴异常");
                return false;
            }

            if (MotionMgr.GetHandler().AxisAbsMoveWithVel(m_nAxisNo, nPos, nSpeed))
            {
                if (wait)
                {
                    WaitMotion();
                }
                return true;
            }
            else
            {
                MessageBox.Show(" 伺服绝对值运动异常，请检查,检查完成后，点击确认按钮，重新发送运动指令");
                return false;
            }


        }
        /// <summary>
        /// 相对位置移动，以mm位置移动
        /// </summary>
        /// <param name="nAxisNo"></param>
        /// <param name="nPos"></param>
        /// <param name="nSpeed">绝对值速度</param>
        /// <returns></returns>
        public bool RelativeMoveWithCfg(double nPos, double nSpeed, bool wait = true)
        {

            if (!IsAxisMotionSafe())
            {
                MessageBox.Show("轴异常");
                return false;
            }
            if (MotionMgr.GetHandler().AxisRelMoveWithVel(m_nAxisNo, nPos, nSpeed))
            {
                if (wait)
                    WaitMotion();
                return true;
            }
            else
            {
                MessageBox.Show($"{m_strAxisName}：伺服相对运动异常，请检查，确认后重新执行运动指令");
                return false;
            }
        }

        /// <summary>
        /// 回原点
        /// </summary>
        /// <param name="priority">优先级</param>
        /// <param name="timeout">超时时间：0 - 系统时间；-1 - 一直等待</param>
        /// <param name="wait">等待回原完成</param>
        public void AxisHome(int timeout = -1, bool wait = true)
        {

            while (true)
            {
                if (!MotionMgr.GetHandler().AxisHome(m_nAxisNo))
                {
                    MessageBox.Show($"{m_strAxisName}：回原失败,点击确认轴重新回原");

                    continue;
                }
                if (wait)
                {

                }
                else
                    break;

            }
        }
        /// <summary>
        /// jog运动
        /// </summary>
        /// <param name="nSpeed"></param>
        public bool JogMove(double nSpeed)
        {
            if (!IsAxisMotionSafe())
            {
                MessageBox.Show("轴异常");
                return false;
            }
            if (MotionMgr.GetHandler().JogMove(m_nAxisNo, nSpeed))
            {
                return true;
            }
            else
            {
                MessageBox.Show($"{m_strAxisName}：伺服Jog运动异常，请检查，确认后重新执行运动指令");
                return false;
            }

        }
        /// <summary>
        /// 伺服正常停止
        /// </summary>
        /// <param name="nAxis">轴号</param>
        public void AxisStop()
        {
            MotionMgr.GetHandler().StopAxis(m_nAxisNo);

        }
        /// <summary>
        /// 等待轴到位
        /// </summary>
        /// <param name="timeout">超时时间</param>
        public void WaitMotion(int timeout = 10000)
        {
            MotionMgr.GetHandler().WaitMotion(m_nAxisNo, timeout);
        }

        public bool IsAxisMotionSafe()
        {
            return true;
        }
    }
}
