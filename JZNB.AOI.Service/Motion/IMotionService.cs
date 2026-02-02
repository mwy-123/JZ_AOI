
using JZNB.AOI.Common;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Model.Motion;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.Motion
{
    public interface IMotionService
    {
        event Action<bool>? IOSafetyEvent;

        MotionAxis? AxisX { get; set; }
        MotionAxis? AxisY { get; set; }
        MotionAxis? AxisY2 { get; set; }
        MotionAxis? AxisZ { get; set; }
        MotionAxis? AxisR { get; set; }
        IoControl? IoControl { get; set; }
        /// <summary>
        /// 是否连接
        /// </summary>
        public bool IsConnected { get; }

        /// <summary>
        /// 连接
        /// </summary>
        /// <param name="ip">IP</param>
        /// <param name="port">端口号</param>
        bool Connect(string ip, int port = 0);

        /// <summary>
        /// 断开
        /// </summary>
        void Disconnect();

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
        void SetAllAxises(MotionAxis axisX, MotionAxis axisY1, MotionAxis axisY2, MotionAxis axisZ, MotionAxis axisR);


        /// <summary>
        /// X,Y,Z,R走动
        /// </summary>
        /// <param name="pos">位置信息</param>
        /// <returns></returns>
        bool GoToPosition(Position pos);


        /// <summary>
        /// 多轴绝对运动2D
        /// </summary>
        /// <param name="pos">按照点位类型</param>
        /// <returns></returns>
        bool AxesAbsMove2D(Position2D pos);
        /// <summary>
        /// 多轴绝对运动3D
        /// </summary>
        /// <param name="pos">按照点位类型</param>
        /// <returns></returns>
        bool AxesAbsMove3D(Position3D pos);
        /// <summary>
        /// 多轴绝对运动ALL
        /// </summary>
        /// <param name="pos">按照点位类型</param>
        /// <returns></returns>
        bool AxesAbsMoveAll(Position pos);

        /// <summary>
        /// 插补运动 XZ平面
        /// </summary>
        /// <param name="pointX">X轴点位集合</param>
        /// <param name="pointZ">Z轴点位集合</param>
        /// <returns></returns>
        bool InterpolationMoveDirX(List<List<Position3D>> position3Ds);

        /// <summary>
        /// 插补运动 YZ平面
        /// </summary>
        /// <param name="pointY">X轴点位集合</param>
        /// <param name="pointZ">Z轴点位集合</param>
        /// <returns></returns>
        bool InterpolationMoveDirY(List<List<Position3D>> position3Ds);

        /// <summary>
        /// 关闭PEG功能和位置映射关系
        /// </summary>
        /// <returns></returns>
        bool ClosePEGAndLocationMapping();

        /// <summary>
        /// 获取XY的机械坐标位置
        /// </summary>
        /// <returns></returns>
        Position2D GetXYStagePos();

        /// <summary>
        /// 获取XYZ的机械坐标位置
        /// </summary>
        /// <returns></returns>
        Position3D GetXYZStagePos();

        /// <summary>
        /// 获取XYZR 的机械坐标位置
        /// </summary>
        /// <returns></returns>
        Position GetXYZRStagePos();

        /// <summary>
        /// 获取XY的机械坐标位置
        /// </summary>
        /// <returns></returns>
        Position2D GetXYStagePos();

        /// <summary>
        /// 获取XYZ的机械坐标位置
        /// </summary>
        /// <returns></returns>
        Position3D GetXYZStagePos();

        /// <summary>
        /// 获取XYZR 的机械坐标位置
        /// </summary>
        /// <returns></returns>
        Position GetXYZRStagePos();
    }
}
