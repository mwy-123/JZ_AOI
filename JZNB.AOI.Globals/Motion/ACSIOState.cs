using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Globals.Motion
{
    public partial class ACSIOState : ObservableObject
    {
        #region 输入状态
        /// <summary>
        /// 设备安全急停
        /// </summary>
        [ObservableProperty]
        private bool iDeviceSafeEMG;
        /// <summary>
        /// 设备安全门
        /// </summary>
        [ObservableProperty]
        private bool iDeviceSafeDoor;
        /// <summary>
        /// 8寸吸附真空
        /// </summary>
        [ObservableProperty]
        private bool i8InchAttachVacuo;
        /// <summary>
        /// 12寸吸附真空
        /// </summary>
        [ObservableProperty]
        private bool i12InchAttachVacuo;
        /// <summary>
        /// 顶ping吸附真空
        /// </summary>
        [ObservableProperty]
        private bool iTopPinAttachVacuo;
        /// <summary>
        /// 8寸在位感应
        /// </summary>
        [ObservableProperty]
        private bool i8InchReignSense;
        /// <summary>
        /// 12寸在位感应
        /// </summary>
        [ObservableProperty]
        private bool i12InchReignSense;
        /// <summary>
        /// 顶ping气缸上到位
        /// </summary>
        [ObservableProperty]
        private bool iTopPinCylUpArrive;
        /// <summary>
        /// 顶ping气缸下到位
        /// </summary>
        [ObservableProperty]
        private bool iTopPinCylDownArrive;
        /// <summary>
        /// 大流量模块气缸伸到位
        /// </summary>
        [ObservableProperty]
        private bool iBigFlowModuleCylOutArrive;
        /// <summary>
        /// 大流量模块气缸缩到位
        /// </summary>
        [ObservableProperty]
        private bool iBigFlowModuleCylBackArrive;
        /// <summary>
        /// 大流量模块锁紧到位
        /// </summary>
        [ObservableProperty]
        private bool iBigFlowModuleLockArrive;
        /// <summary>
        /// 大流量模块松开到位
        /// </summary>
        [ObservableProperty]
        private bool iBigFlowModuleReleaseArrive;
        /// <summary>
        /// 大流量真空吸附到位
        /// </summary>
        [ObservableProperty]
        private bool iBigFlowVacuoAttachArrive;
        /// <summary>
        /// 离子风棒异常
        /// </summary>
        [ObservableProperty]
        private bool iIonWindAbnormal;
        /// <summary>
        /// 气源正压表
        /// </summary>
        [ObservableProperty]
        private bool iAirSourcePlus;
        /// <summary>
        /// 气源负压表
        /// </summary>
        [ObservableProperty]
        private bool iAirSourceMinus;
        /// <summary>
        /// 气浮台气压表
        /// </summary>
        [ObservableProperty]
        private bool iAirStageAirPress;
        /// <summary>
        /// STAGE IN0 :Robot AM Retract
        /// </summary>
        [ObservableProperty]
        private bool iRobotAMRetract;
        /// <summary>
        /// TTV晶圆在位感应
        /// </summary>
        [ObservableProperty]
        private bool iTTVWaferReignSense;
        /// <summary>
        /// TTV真空吸附到位
        /// </summary>
        [ObservableProperty]
        private bool iTTVVacuoAttachArrive;
        /// <summary>
        /// 微观左门1打开
        /// </summary>
        [ObservableProperty]
        private bool iMicroLeftDoor1Open;
        #endregion

        #region 输出状态
        /// <summary>
        /// 顶ping气缸上
        /// </summary>
        [ObservableProperty]
        private bool oTopPinCylUp;
        /// <summary>
        /// 顶ping气缸下
        /// </summary>
        [ObservableProperty]
        private bool oTopPinCylDown;
        /// <summary>
        /// 8寸真空吸附
        /// </summary>
        [ObservableProperty]
        private bool o8InchVacuoAttach;
        /// <summary>
        /// 12寸真空吸附
        /// </summary>
        [ObservableProperty]
        private bool o12InchVacuoAttach;
        /// <summary>
        /// 顶ping真空吸附
        /// </summary>
        [ObservableProperty]
        private bool oTopPinVacuoAttach;
        /// <summary>
        /// 大流量模块气缸伸
        /// </summary>
        [ObservableProperty]
        private bool oBigFlowModuleCylOut;
        /// <summary>
        /// 大流量模块气缸缩
        /// </summary>
        [ObservableProperty]
        private bool oBigFlowModuleCylBack;
        /// <summary>
        /// 大流量模块锁紧
        /// </summary>
        [ObservableProperty]
        private bool oBigFlowModuleLock;
        /// <summary>
        /// 大流量模块松开
        /// </summary>
        [ObservableProperty]
        private bool oBigFlowModuleRelease;
        /// <summary>
        /// 大流量真空吸附
        /// </summary>
        [ObservableProperty]
        private bool oBigFlowVacuoAttach;
        /// <summary>
        /// IR光源点亮
        /// </summary>
        [ObservableProperty]
        private bool oIRLightSource;
        /// <summary>
        /// 可见光源点亮
        /// </summary>
        [ObservableProperty]
        private bool oVisibleLightSource;
        /// <summary>
        /// XY轴飞拍切换
        /// </summary>
        [ObservableProperty]
        private bool oXYAxisFlyToggled;
        /// <summary>
        /// 相机飞拍/定拍切换
        /// </summary>
        [ObservableProperty]
        private bool oCameraFlyOrFixedToggled;
        /// <summary>
        /// 相机定拍触发
        /// </summary>
        [ObservableProperty]
        private bool oCameraFixedTigger;
        /// <summary>
        /// 四色灯绿
        /// </summary>
        [ObservableProperty]
        private bool oFourColorLightGreen;
        /// <summary>
        /// 四色灯黄
        /// </summary>
        [ObservableProperty]
        private bool oFourColorLightYellow;
        /// <summary>
        /// 四色灯红
        /// </summary>
        [ObservableProperty]
        private bool oFourColorLightRed;
        /// <summary>
        /// 四色灯蓝
        /// </summary>
        [ObservableProperty]
        private bool otFourColorLightBlue;
        /// <summary>
        /// 四色灯蜂鸣器
        /// </summary>
        [ObservableProperty]
        private bool oFourColorLightBuzzer;
        /// <summary>
        /// 安全门解锁
        /// </summary>
        [ObservableProperty]
        private bool oSafeDoorUnblock;
        /// <summary>
        /// EFEM IN 0 :STAGE Busy
        /// </summary>
        [ObservableProperty]
        private bool oSTAGEBusy;
        /// <summary>
        /// EFEM IN 1 :Wafer Present
        /// </summary>
        [ObservableProperty]
        private bool oWaferPresent;
        /// <summary>
        /// EFEM IN 2 :LL Door Open
        /// </summary>
        [ObservableProperty]
        private bool oLLDoorOpen;
        /// <summary>
        /// 宏观平台夹子气缸夹
        /// </summary>
        [ObservableProperty]
        private bool oStageClipCylClip;
        /// <summary>
        /// TTV轴错误清除
        /// </summary>
        [ObservableProperty]
        private bool oTTVAxisErrorClear;
        /// <summary>
        /// TTV真空吸附
        /// </summary>
        [ObservableProperty]
        private bool oTTVVacuoAttach;

        #endregion

    }
}
