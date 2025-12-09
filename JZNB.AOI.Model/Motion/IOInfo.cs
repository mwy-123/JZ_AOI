using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Motion
{
    public partial class IOInfo : ObservableObject
    {
        #region 输入显示标签
        /// <summary>
        /// 设备安全急停
        /// </summary>
        [ObservableProperty]
        private  string inDeviceSafeEMG = "IP0.0";
        /// <summary>
        /// 设备安全门
        /// </summary>
        [ObservableProperty]
        private  string inDeviceSafeDoor = "IP0.1";
        /// <summary>
        /// 8寸吸附真空
        /// </summary>
        [ObservableProperty]
        private  string inAdsorbVacuo8 = "IP0.2";
        /// <summary>
        /// 12寸吸附真空
        /// </summary>
        [ObservableProperty]
        private  string inAdsorbVacuo12 = "IP0.3";
        /// <summary>
        /// 顶ping吸附真空
        /// </summary>
        [ObservableProperty]
        private  string inPingAdsorbVacuo = "IP0.4";
        /// <summary>
        /// 8寸在位感应
        /// </summary>
        [ObservableProperty]
        private  string inReignSense8 = "IP0.5";
        /// <summary>
        /// 12寸在位感应
        /// </summary>
        [ObservableProperty]
        private  string inReignSense12 = "IP0.6";
        /// <summary>
        /// 顶ping气缸上到位
        /// </summary>
        [ObservableProperty]
        private  string inPingCylUpArrive = "IP0.7";
        /// <summary>
        /// 顶ping气缸下到位
        /// </summary>
        [ObservableProperty]
        private  string inPingCylDownArrive = "IP1.0";
        /// <summary>
        /// 大流量模块气缸伸到位
        /// </summary>
        [ObservableProperty]
        private  string inFlowCylOutArrive = "IP1.1";
        /// <summary>
        /// 大流量模块气缸缩到位
        /// </summary>
        [ObservableProperty]
        private  string inFlowCylBackArrive = "IP1.2";
        /// <summary>
        /// 大流量模块锁紧到位
        /// </summary>
        [ObservableProperty]
        private  string inFlowModuleLockArrive = "IP1.3";
        /// <summary>
        /// 大流量模块松开到位
        /// </summary>
        [ObservableProperty]
        private  string inFlowModuleReleaseArrive = "IP1.4";
        /// <summary>
        /// 大流量真空吸附到位
        /// </summary>
        [ObservableProperty]
        private  string inFlowVacuoAdsorbArrive = "IP1.5";
        /// <summary>
        /// 离子风棒异常
        /// </summary>
        [ObservableProperty]
        private  string inIonWindAbnormal = "IP1.6";
        /// <summary>
        /// 气源正压表
        /// </summary>
        [ObservableProperty]
        private  string inAirSourcePlus = "IP1.7";
        /// <summary>
        /// 气源负压表
        /// </summary>
        [ObservableProperty]
        private  string inAirSourceMinus = "IP2.0";
        /// <summary>
        /// 气浮台气压表
        /// </summary>
        [ObservableProperty]
        private  string inAirStageAirPress = "IP2.1";
        /// <summary>
        /// STAGE IN0 :Robot AM Retract
        /// </summary>
        [ObservableProperty]
        private  string inRobotAMRetract = "IP3.0";
        /// <summary>
        /// TTV晶圆在位感应
        /// </summary>
        [ObservableProperty]
        private  string inTTVWaferReignSense = "IP10.0";
        /// <summary>
        /// TTV真空吸附到位
        /// </summary>
        [ObservableProperty]
        private  string inTTVVacuoAdsorbArrive = "IP10.1";
        /// <summary>
        /// 微观左门1打开
        /// </summary>
        [ObservableProperty]
        private  string inMicroLeftDoor1Open = "IP6.0";
        #endregion

        #region 输出显示标签
        /// <summary>
        /// 顶ping气缸上
        /// </summary>
        [ObservableProperty]
        private string outPingCylUp = "OP0.0";
        /// <summary>
        /// 顶ping气缸下
        /// </summary>
        [ObservableProperty]
        private string outPingCylDown = "OP0.1";
        /// <summary>
        /// 8寸真空吸附
        /// </summary>
        [ObservableProperty]
        private string outVacuoAdsorb8 = "OP0.2";
        /// <summary>
        /// 12寸真空吸附
        /// </summary>
        [ObservableProperty]
        private string outVacuoAdsorb12 = "OP0.3";
        /// <summary>
        /// 顶ping真空吸附
        /// </summary>
        [ObservableProperty]
        private string outPingVacuoAdsorb = "OP0.4";
        /// <summary>
        /// 大流量模块气缸伸
        /// </summary>
        [ObservableProperty]
        private string outFlowCylOut = "OP0.5";
        /// <summary>
        /// 大流量模块气缸缩
        /// </summary>
        [ObservableProperty]
        private string outFlowCylBack = "OP0.6";
        /// <summary>
        /// 大流量模块锁紧
        /// </summary>
        [ObservableProperty]
        private string outFlowModuleLock = "OP0.7";
        /// <summary>
        /// 大流量模块松开
        /// </summary>
        [ObservableProperty]
        private string outFlowModuleRelease = "OP1.0";
        /// <summary>
        /// 大流量真空吸附
        /// </summary>
        [ObservableProperty]
        private string outFlowVacuoAdsorb = "OP1.1";
        /// <summary>
        /// IR光源点亮
        /// </summary>
        [ObservableProperty]
        private string outIRLightSource = "OP1.2";
        /// <summary>
        /// 可见光源点亮
        /// </summary>
        [ObservableProperty]
        private string outVisibleLightSource = "OP1.3";
        /// <summary>
        /// XY轴飞拍切换
        /// </summary>
        [ObservableProperty]
        private string outXYAxisFlyToggle = "OP1.4";
        /// <summary>
        /// 相机飞拍/定拍切换
        /// </summary>
        [ObservableProperty]
        private string outCameraModeChange = "OP1.5";
        /// <summary>
        /// 相机定拍触发
        /// </summary>
        [ObservableProperty]
        private string outCameraFixedTigger = "OP1.6";
        /// <summary>
        /// 四色灯绿
        /// </summary>
        [ObservableProperty]
        private string outFourColorLightGreen = "OP2.0";
        /// <summary>
        /// 四色灯黄
        /// </summary>
        [ObservableProperty]
        private string outFourColorLightYellow = "OP2.1";
        /// <summary>
        /// 四色灯红
        /// </summary>
        [ObservableProperty]
        private string outFourColorLightRed = "OP2.2";
        /// <summary>
        /// 四色灯蓝
        /// </summary>
        [ObservableProperty]
        private string outFourColorLightBlue = "OP2.3";
        /// <summary>
        /// 四色灯蜂鸣器
        /// </summary>
        [ObservableProperty]
        private string outFourColorLightBuzzer = "OP2.4";
        /// <summary>
        /// 安全门解锁
        /// </summary>
        [ObservableProperty]
        private string outSafeDoorUnblock = "OP2.5";
        /// <summary>
        /// EFEM IN 0 :STAGE Busy
        /// </summary>
        [ObservableProperty]
        private string outSTAGEBusy = "OP3.0";
        /// <summary>
        /// EFEM IN 1 :Wafer Present
        /// </summary>
        [ObservableProperty]
        private string outWaferPresent = "OP3.1";
        /// <summary>
        /// EFEM IN 2 :LL Door Open
        /// </summary>
        [ObservableProperty]
        private string outLLDoorOpen = "OP3.2";
        /// <summary>
        /// 宏观平台夹子气缸夹
        /// </summary>
        [ObservableProperty]
        private string outStageClipCyl = "OP4.0";
        /// <summary>
        /// TTV轴错误清除
        /// </summary>
        [ObservableProperty]
        private string outTTVAxisErrorClear = "OP10.0";
        /// <summary>
        /// TTV真空吸附
        /// </summary>
        [ObservableProperty]
        private string outTTVVacuoAdsorb = "OP10.1";

        #endregion

       

    }
}
