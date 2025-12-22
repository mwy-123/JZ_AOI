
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
        bool Connect(string ip, int port = 0);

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
        bool GoToPosition(Position pos);
        /// <summary>
        /// 多轴绝对运动
        /// </summary>
        /// <param name="pos">点位</param>
        /// <param name="MotionAxis">需要移动的轴</param>
        /// <returns></returns>
        public bool AxesAbsMove(object pos);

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
        bool InterpolationMoveXZ(List<double> pointX, List<double> pointZ);

        /// <summary>
        /// 插补运动 YZ平面
        /// </summary>
        /// <param name="pointY">X轴点位集合</param>
        /// <param name="pointZ">Z轴点位集合</param>
        /// <returns></returns>
        bool InterpolationMoveYZ(List<double> pointY, List<double> pointZ);

        /// <summary>
        /// 关闭PEG功能和位置映射关系
        /// </summary>
        /// <returns></returns>
        bool ClosePEGAndLocationMapping();




        #region 设置输出信号

        /// <summary>
        /// 设置顶pin气缸
        /// </summary>
        /// <param name="value">true：朝上 fasle：朝下</param>
        /// <returns>是否执行成功</returns>
        bool SetPinCylinderUp(bool value);
        /// <summary>
        /// 设置大流量模块气缸
        /// </summary>
        /// <param name="value">true：伸出 fasle：缩回</param>
        /// <returns>是否执行成功</returns>
        bool SetExtendFlowCylinder(bool value);
        /// <summary>
        /// 设置大流量模块锁
        /// </summary>
        /// <param name="value">true：锁紧 fasle：松开</param>
        /// <returns>是否执行成功</returns>
        bool SetLockFlowModule(bool value);
        /// <summary>
        /// 设置8寸真空吸附
        /// </summary>
        /// <param name="value">true：吸附 fasle：松开</param>
        /// <returns>是否执行成功</returns>
        bool SetAttachVacuoFor8Inch(bool value);
        /// <summary>
        /// 设置12寸真空吸附
        /// </summary>
        /// <param name="value">true：吸附 fasle：松开</param>
        /// <returns>是否执行成功</returns>
        bool SetAttachVacuoFor12Inch(bool value);
        /// <summary>
        /// 设置顶ping真空吸附
        /// </summary>
        /// <param name="value">true：吸附 fasle：松开</param>
        /// <returns>是否执行成功</returns>
        bool SetTopPinVacuoAttach(bool value);
        /// <summary>
        /// 设置大流量真空吸附
        /// </summary>
        /// <param name="value">true：吸附 fasle：松开</param>
        /// <returns>是否执行成功</returns>
        bool SetBigFlowVacuoAttach(bool value);
        /// <summary>
        /// 设置IR光源点亮
        /// </summary>
        /// <param name="value">true：亮 fasle：灭</param>
        /// <returns>是否执行成功</returns>
        bool SetIRLightSource(bool value);
        /// <summary>
        /// 设置可见光源点亮
        /// </summary>
        /// <param name="value">true：亮 fasle：灭</param>
        /// <returns>是否执行成功</returns>
        bool SetVisibleLightSource(bool value);
        /// <summary>
        /// 设置XY轴飞拍切换
        /// </summary>
        /// <param name="value">true：X轴 fasle：Y轴</param>
        /// <returns>是否执行成功</returns>
        bool SetXYAxisFlyToggled(bool value);
        /// <summary>
        /// 设置相机飞拍/定拍切换
        /// </summary>
        /// <param name="value">true：定拍 fasle：飞拍</param>
        /// <returns>是否执行成功</returns>
        bool SetCameraFlyOrFixedToggled(bool value);
        /// <summary>
        /// 设置相机定拍触发
        /// </summary>
        /// <param name="value">true：触发 fasle：关闭</param>
        /// <returns>是否执行成功</returns>
        bool SetCameraFixedTigger(bool value);
        /// <summary>
        /// 设置四色灯绿
        /// </summary>
        /// <param name="value">true：亮 fasle：灭</param>
        /// <returns>是否执行成功</returns>
        bool SetFourColorLightGreen(bool value);
        /// <summary>
        /// 设置四色灯黄
        /// </summary>
        /// <param name="value">true：亮 fasle：灭</param>
        /// <returns>是否执行成功</returns>
        bool SetFourColorLightYellow(bool value);
        /// <summary>
        /// 设置四色灯红
        /// </summary>
        /// <param name="value">true：亮 fasle：灭</param>
        /// <returns>是否执行成功</returns>
        bool SetFourColorLightRed(bool value);
        /// <summary>
        /// 设置四色灯蓝
        /// </summary>
        /// <param name="value">true：亮 fasle：灭</param>
        /// <returns>是否执行成功</returns>
        bool SetFourColorLightBlue(bool value);
        /// <summary>
        /// 设置四色灯蜂鸣器
        /// </summary>
        /// <param name="value">true：响 fasle：不响</param>
        /// <returns>是否执行成功</returns>
        bool SetFourColorLightBuzzer(bool value);
        /// <summary>
        /// 设置安全门解锁
        /// </summary>
        /// <param name="value">true：解锁 fasle：锁紧</param>
        /// <returns>是否执行成功</returns>
        bool SetSafeDoorUnblock(bool value);
        /// <summary>
        /// 设置EFEM IN 0 :STAGE Busy
        /// </summary>
        /// <param name="value">true： fasle：</param>
        /// <returns>是否执行成功</returns>
        bool SetSTAGEBusy(bool value);
        /// <summary>
        /// 设置EFEM IN 1 :Wafer Present
        /// </summary>
        /// <param name="value">true： fasle：</param>
        /// <returns>是否执行成功</returns>
        bool SetWaferPresent(bool value);
        /// <summary>
        /// 设置EFEM IN 2 :LL Door Open
        /// </summary>
        /// <param name="value">true：开 fasle：关</param>
        /// <returns>是否执行成功</returns>
        bool SetLLDoorOpen(bool value);
        /// <summary>
        /// 设置宏观平台夹子气缸夹
        /// </summary>
        /// <param name="value">true：夹 fasle：松开</param>
        /// <returns>是否执行成功</returns>
        bool SetStageClipCylClip(bool value);
        /// <summary>
        /// 设置TTV轴错误清除
        /// </summary>
        /// <param name="value">true：清楚 fasle：停止</param>
        /// <returns>是否执行成功</returns>
        bool SetTTVAxisErrorClear(bool value);
        /// <summary>
        /// 设置TTV真空吸附
        /// </summary>
        /// <param name="value">true：吸附 fasle：松开</param>
        /// <returns>是否执行成功</returns>
        bool SetTTVVacuoAttach(bool value);
        #endregion

        #region 获取输入信号

        /// <summary>
        /// 获取设备安全急停
        /// </summary>
        /// <returns>信号状态</returns>
        bool GetDeviceSafeEMG();
        /// <summary>
        /// 获取设备安全门
        /// </summary>
        /// <returns>信号状态</returns>
        bool GetDeviceSafeDoor();
        /// <summary>
        /// 获取8寸吸附真空
        /// </summary>
        /// <returns>信号状态</returns>
        bool Get8InchAttachVacuo();
        /// <summary>
        /// 获取12寸吸附真空
        /// </summary>
        /// <returns>信号状态</returns>
        bool Get12InchAttachVacuo();
        /// <summary>
        /// 获取顶ping吸附真空
        /// </summary>
        /// <returns>信号状态</returns>
        bool GetTopPinAttachVacuo();
        /// <summary>
        /// 获取8寸在位感应
        /// </summary>
        /// <returns>信号状态</returns>
        bool Get8InchReignSense();
        /// <summary>
        /// 获取12寸在位感应
        /// </summary>
        /// <returns>信号状态</returns>
        bool Get12InchReignSense();
        /// <summary>
        /// 获取顶ping气缸上到位
        /// </summary>
        /// <returns>信号状态</returns>
        bool GetTopPinCylUpArrive();
        /// <summary>
        /// 获取顶ping气缸下到位
        /// </summary>
        /// <returns>信号状态</returns>
        bool GetTopPinCylDownArrive();
        /// <summary>
        /// 获取大流量模块气缸伸到位
        /// </summary>
        /// <returns>信号状态</returns>
        bool GetBigFlowModuleCylOutArrive();

        /// <summary>
        /// 获取大流量模块气缸缩到位
        /// </summary>
        /// <returns>信号状态</returns>
        bool GetBigFlowModuleCylBackArrive();
        /// <summary>
        /// 获取大流量模块锁紧到位
        /// </summary>
        /// <returns>信号状态</returns>
        bool GetBigFlowModuleLockArrive();
        /// <summary>
        /// 获取大流量模块松开到位
        /// </summary>
        /// <returns>信号状态</returns>
        bool GetBigFlowModuleReleaseArrive();
        /// <summary>
        /// 获取大流量真空吸附到位
        /// </summary>
        /// <returns>信号状态</returns>
        bool GetBigFlowVacuoAttachArrive();
        /// <summary>
        /// 获取离子风棒异常
        /// </summary>
        /// <returns>信号状态</returns>
        bool GetIonWindAbnormal();
        /// <summary>
        /// 获取气源正压表
        /// </summary>
        /// <returns>信号状态</returns>
        bool GetAirSourcePlus();
        /// <summary>
        /// 获取气源负压表
        /// </summary>
        /// <returns>信号状态</returns>
        bool GetAirSourceMinus();
        /// <summary>
        /// 获取气浮台气压表
        /// </summary>
        /// <returns>信号状态</returns>
        bool GetAirStageAirPress();
        /// <summary>
        /// 获取STAGE IN0 :Robot AM Retract
        /// </summary>
        /// <returns>信号状态</returns>
        bool GetRobotAMRetract();
        /// <summary>
        /// 获取TTV晶圆在位感应
        /// </summary>
        /// <returns>信号状态</returns>
        bool GetTTVWaferReignSense();
        /// <summary>
        /// 获取TTV真空吸附到位
        /// </summary>
        /// <returns>信号状态</returns>
        bool GetTTVVacuoAttachArrive();
        /// <summary>
        /// 获取微观左门1打开
        /// </summary>
        /// <returns>信号状态</returns>
        bool GetMicroLeftDoor1Open();

        #endregion


    }
}
