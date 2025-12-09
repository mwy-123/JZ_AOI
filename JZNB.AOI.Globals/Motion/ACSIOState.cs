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
        private bool inDeviceSafeEMG;
        /// <summary>
        /// 设备安全门
        /// </summary>
        [ObservableProperty]
        private bool inDeviceSafeDoor;
        /// <summary>
        /// 8寸吸附真空
        /// </summary>
        [ObservableProperty]
        private bool inAdsorbVacuo8 ;
        /// <summary>
        /// 12寸吸附真空
        /// </summary>
        [ObservableProperty]
        private bool inAdsorbVacuo12 ;
        /// <summary>
        /// 顶ping吸附真空
        /// </summary>
        [ObservableProperty]
        private bool inPingAdsorbVacuo;
        /// <summary>
        /// 8寸在位感应
        /// </summary>
        [ObservableProperty]
        private bool inReignSense8 ;
        /// <summary>
        /// 12寸在位感应
        /// </summary>
        [ObservableProperty]
        private bool inReignSense12 ;
        /// <summary>
        /// 顶ping气缸上到位
        /// </summary>
        [ObservableProperty]
        private bool inPingCylUpArrive ;
        /// <summary>
        /// 顶ping气缸下到位
        /// </summary>
        [ObservableProperty]
        private bool inPingCylDownArrive ;
        /// <summary>
        /// 大流量模块气缸伸到位
        /// </summary>
        [ObservableProperty]
        private bool inFlowCylOutArrive ;
        /// <summary>
        /// 大流量模块气缸缩到位
        /// </summary>
        [ObservableProperty]
        private bool inFlowCylBackArrive ;
        /// <summary>
        /// 大流量模块锁紧到位
        /// </summary>
        [ObservableProperty]
        private bool inFlowModuleLockArrive ;
        /// <summary>
        /// 大流量模块松开到位
        /// </summary>
        [ObservableProperty]
        private bool inFlowModuleReleaseArrive ;
        /// <summary>
        /// 大流量真空吸附到位
        /// </summary>
        [ObservableProperty]
        private bool inFlowVacuoAdsorbArrive ;
        /// <summary>
        /// 离子风棒异常
        /// </summary>
        [ObservableProperty]
        private bool inIonWindAbnormal ;
        /// <summary>
        /// 气源正压表
        /// </summary>
        [ObservableProperty]
        private bool inAirSourcePlus ;
        /// <summary>
        /// 气源负压表
        /// </summary>
        [ObservableProperty]
        private bool inAirSourceMinus ;
        /// <summary>
        /// 气浮台气压表
        /// </summary>
        [ObservableProperty]
        private bool inAirStageAirPress;
        /// <summary>
        /// STAGE IN0 :Robot AM Retract
        /// </summary>
        [ObservableProperty]
        private bool inRobotAMRetract ;
        /// <summary>
        /// TTV晶圆在位感应
        /// </summary>
        [ObservableProperty]
        private bool inTTVWaferReignSense ;
        /// <summary>
        /// TTV真空吸附到位
        /// </summary>
        [ObservableProperty]
        private bool inTTVVacuoAdsorbArrive ;
        /// <summary>
        /// 微观左门1打开
        /// </summary>
        [ObservableProperty]
        private bool inMicroLeftDoor1Open ;
        #endregion

        #region 输出状态
        /// <summary>
        /// 顶ping气缸上
        /// </summary>
        [ObservableProperty]
        private bool outPingCylUp;
        /// <summary>
        /// 顶ping气缸下
        /// </summary>
        [ObservableProperty]
        private bool outPingCylDown;
        /// <summary>
        /// 8寸真空吸附
        /// </summary>
        [ObservableProperty]
        private bool outVacuoAdsorb8;
        /// <summary>
        /// 12寸真空吸附
        /// </summary>
        [ObservableProperty]
        private bool outVacuoAdsorb12;
        /// <summary>
        /// 顶ping真空吸附
        /// </summary>
        [ObservableProperty]
        private bool outPingVacuoAdsorb;
        /// <summary>
        /// 大流量模块气缸伸
        /// </summary>
        [ObservableProperty]
        private bool outFlowCylOut;
        /// <summary>
        /// 大流量模块气缸缩
        /// </summary>
        [ObservableProperty]
        private bool outFlowCylBack;
        /// <summary>
        /// 大流量模块锁紧
        /// </summary>
        [ObservableProperty]
        private bool outFlowModuleLock;
        /// <summary>
        /// 大流量模块松开
        /// </summary>
        [ObservableProperty]
        private bool outFlowModuleRelease;
        /// <summary>
        /// 大流量真空吸附
        /// </summary>
        [ObservableProperty]
        private bool outFlowVacuoAdsorb;
        /// <summary>
        /// IR光源点亮
        /// </summary>
        [ObservableProperty]
        private bool outIRLightSource;
        /// <summary>
        /// 可见光源点亮
        /// </summary>
        [ObservableProperty]
        private bool outVisibleLightSource;
        /// <summary>
        /// XY轴飞拍切换
        /// </summary>
        [ObservableProperty]
        private bool outXYAxisFlyToggle;
        /// <summary>
        /// 相机飞拍/定拍切换
        /// </summary>
        [ObservableProperty]
        private bool outCameraModeChange;
        /// <summary>
        /// 相机定拍触发
        /// </summary>
        [ObservableProperty]
        private bool outCameraFixedTigger;
        /// <summary>
        /// 四色灯绿
        /// </summary>
        [ObservableProperty]
        private bool outFourColorLightGreen;
        /// <summary>
        /// 四色灯黄
        /// </summary>
        [ObservableProperty]
        private bool outFourColorLightYellow;
        /// <summary>
        /// 四色灯红
        /// </summary>
        [ObservableProperty]
        private bool outFourColorLightRed ;
        /// <summary>
        /// 四色灯蓝
        /// </summary>
        [ObservableProperty]
        private bool outFourColorLightBlue ;
        /// <summary>
        /// 四色灯蜂鸣器
        /// </summary>
        [ObservableProperty]
        private bool outFourColorLightBuzzer ;
        /// <summary>
        /// 安全门解锁
        /// </summary>
        [ObservableProperty]
        private bool outSafeDoorUnblock ;
        /// <summary>
        /// EFEM IN 0 :STAGE Busy
        /// </summary>
        [ObservableProperty]
        private bool outSTAGEBusy ;
        /// <summary>
        /// EFEM IN 1 :Wafer Present
        /// </summary>
        [ObservableProperty]
        private bool outWaferPresent;
        /// <summary>
        /// EFEM IN 2 :LL Door Open
        /// </summary>
        [ObservableProperty]
        private bool outLLDoorOpen ;
        /// <summary>
        /// 宏观平台夹子气缸夹
        /// </summary>
        [ObservableProperty]
        private bool outStageClipCyl ;
        /// <summary>
        /// TTV轴错误清除
        /// </summary>
        [ObservableProperty]
        private bool outTTVAxisErrorClear ;
        /// <summary>
        /// TTV真空吸附
        /// </summary>
        [ObservableProperty]
        private bool outTTVVacuoAdsorb ;

        #endregion

    }
}
