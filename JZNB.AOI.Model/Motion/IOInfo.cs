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
        //#region 输入显示标签
        ///// <summary>
        ///// 设备安全急停
        ///// </summary>
        //[ObservableProperty]
        //private string iDeviceSafeEMG = "IP0.0";
        ///// <summary>
        ///// 设备安全门
        ///// </summary>
        //[ObservableProperty]
        //private string iDeviceSafeDoor = "IP0.1";
        ///// <summary>
        ///// 8寸吸附真空
        ///// </summary>
        //[ObservableProperty]
        //private string i8InchAttachVacuo = "IP0.2";
        ///// <summary>
        ///// 12寸吸附真空
        ///// </summary>
        //[ObservableProperty]
        //private string i12InchAttachVacuo = "IP0.3";
        ///// <summary>
        ///// 顶ping吸附真空
        ///// </summary>
        //[ObservableProperty]
        //private string iTopPinAttachVacuo = "IP0.4";
        ///// <summary>
        ///// 8寸在位感应
        ///// </summary>
        //[ObservableProperty]
        //private string i8InchReignSense = "IP0.5";
        ///// <summary>
        ///// 12寸在位感应
        ///// </summary>
        //[ObservableProperty]
        //private string i12InchReignSense = "IP0.6";
        ///// <summary>
        ///// 顶ping气缸上到位
        ///// </summary>
        //[ObservableProperty]
        //private string iTopPinCylUpArrive = "IP0.7";
        ///// <summary>
        ///// 顶ping气缸下到位
        ///// </summary>
        //[ObservableProperty]
        //private string iTopPinCylDownArrive = "IP1.0";
        ///// <summary>
        ///// 大流量模块气缸伸到位
        ///// </summary>
        //[ObservableProperty]
        //private string iBigFlowModuleCylOutArrive = "IP1.1";
        ///// <summary>
        ///// 大流量模块气缸缩到位
        ///// </summary>
        //[ObservableProperty]
        //private string iBigFlowModuleCylBackArrive = "IP1.2";
        ///// <summary>
        ///// 大流量模块锁紧到位
        ///// </summary>
        //[ObservableProperty]
        //private string iBigFlowModuleLockArrive = "IP1.3";
        ///// <summary>
        ///// 大流量模块松开到位
        ///// </summary>
        //[ObservableProperty]
        //private string iBigFlowModuleReleaseArrive = "IP1.4";
        ///// <summary>
        ///// 大流量真空吸附到位
        ///// </summary>
        //[ObservableProperty]
        //private string iBigFlowVacuoAttachArrive = "IP1.5";
        ///// <summary>
        ///// 离子风棒异常
        ///// </summary>
        //[ObservableProperty]
        //private string iIonWindAbnormal = "IP1.6";
        ///// <summary>
        ///// 气源正压表
        ///// </summary>
        //[ObservableProperty]
        //private string iAirSourcePlus = "IP1.7";
        ///// <summary>
        ///// 气源负压表
        ///// </summary>
        //[ObservableProperty]
        //private string iAirSourceMinus = "IP2.0";
        ///// <summary>
        ///// 气浮台气压表
        ///// </summary>
        //[ObservableProperty]
        //private string iAirStageAirPress = "IP2.1";
        ///// <summary>
        ///// STAGE IN0 :Robot AM Retract
        ///// </summary>
        //[ObservableProperty]
        //private string iRobotAMRetract = "IP3.0";
        ///// <summary>
        ///// TTV晶圆在位感应
        ///// </summary>
        //[ObservableProperty]
        //private string iTTVWaferReignSense = "IP10.0";
        ///// <summary>
        ///// TTV真空吸附到位
        ///// </summary>
        //[ObservableProperty]
        //private string iTTVVacuoAttachArrive = "IP10.1";
        ///// <summary>
        ///// 微观左门1打开
        ///// </summary>
        //[ObservableProperty]
        //private string iMicroLeftDoor1Open = "IP6.0";
        //#endregion

        //#region 输出显示标签
        ///// <summary>
        ///// 顶ping气缸上
        ///// </summary>
        //[ObservableProperty]
        //private string oTopPinCylUp = "OP0.0";
        ///// <summary>
        ///// 顶ping气缸下
        ///// </summary>
        //[ObservableProperty]
        //private string oTopPinCylDown = "OP0.1";
        ///// <summary>
        ///// 8寸真空吸附
        ///// </summary>
        //[ObservableProperty]
        //private string o8InchVacuoAttach = "OP0.2";
        ///// <summary>
        ///// 12寸真空吸附
        ///// </summary>
        //[ObservableProperty]
        //private string o12InchVacuoAttach = "OP0.3";
        ///// <summary>
        ///// 顶ping真空吸附
        ///// </summary>
        //[ObservableProperty]
        //private string oTopPinVacuoAttach = "OP0.4";
        ///// <summary>
        ///// 大流量模块气缸伸
        ///// </summary>
        //[ObservableProperty]
        //private string oBigFlowModuleCylOut = "OP0.5";
        ///// <summary>
        ///// 大流量模块气缸缩
        ///// </summary>
        //[ObservableProperty]
        //private string oBigFlowModuleCylBack = "OP0.6";
        ///// <summary>
        ///// 大流量模块锁紧
        ///// </summary>
        //[ObservableProperty]
        //private string oBigFlowModuleLock = "OP0.7";
        ///// <summary>
        ///// 大流量模块松开
        ///// </summary>
        //[ObservableProperty]
        //private string oBigFlowModuleRelease = "OP1.0";
        ///// <summary>
        ///// 大流量真空吸附
        ///// </summary>
        //[ObservableProperty]
        //private string oBigFlowVacuoAttach = "OP1.1";
        ///// <summary>
        ///// IR光源点亮
        ///// </summary>
        //[ObservableProperty]
        //private string oIRLightSource = "OP1.2";
        ///// <summary>
        ///// 可见光源点亮
        ///// </summary>
        //[ObservableProperty]
        //private string oVisibleLightSource = "OP1.3";
        ///// <summary>
        ///// XY轴飞拍切换
        ///// </summary>
        //[ObservableProperty]
        //private string oXYAxisFlyToggled = "OP1.4";
        ///// <summary>
        ///// 相机飞拍/定拍切换
        ///// </summary>
        //[ObservableProperty]
        //private string oCameraFlyOrFixedToggled = "OP1.5";
        ///// <summary>
        ///// 相机定拍触发
        ///// </summary>
        //[ObservableProperty]
        //private string oCameraFixedTigger = "OP1.6";
        ///// <summary>
        ///// 四色灯绿
        ///// </summary>
        //[ObservableProperty]
        //private string oFourColorLightGreen = "OP2.0";
        ///// <summary>
        ///// 四色灯黄
        ///// </summary>
        //[ObservableProperty]
        //private string oFourColorLightYellow = "OP2.1";
        ///// <summary>
        ///// 四色灯红
        ///// </summary>
        //[ObservableProperty]
        //private string oFourColorLightRed = "OP2.2";
        ///// <summary>
        ///// 四色灯蓝
        ///// </summary>
        //[ObservableProperty]
        //private string oFourColorLightBlue = "OP2.3";
        ///// <summary>
        ///// 四色灯蜂鸣器
        ///// </summary>
        //[ObservableProperty]
        //private string oFourColorLightBuzzer = "OP2.4";
        ///// <summary>
        ///// 安全门解锁
        ///// </summary>
        //[ObservableProperty]
        //private string oSafeDoorUnblock = "OP2.5";
        ///// <summary>
        ///// EFEM IN 0 :STAGE Busy
        ///// </summary>
        //[ObservableProperty]
        //private string oSTAGEBusy = "OP3.0";
        ///// <summary>
        ///// EFEM IN 1 :Wafer Present
        ///// </summary>
        //[ObservableProperty]
        //private string oWaferPresent = "OP3.1";
        ///// <summary>
        ///// EFEM IN 2 :LL Door Open
        ///// </summary>
        //[ObservableProperty]
        //private string oLLDoorOpen = "OP3.2";
        ///// <summary>
        ///// 宏观平台夹子气缸夹
        ///// </summary>
        //[ObservableProperty]
        //private string oStageClipCylClip = "OP4.0";
        ///// <summary>
        ///// TTV轴错误清除
        ///// </summary>
        //[ObservableProperty]
        //private string oTTVAxisErrorClear = "OP10.0";
        ///// <summary>
        ///// TTV真空吸附
        ///// </summary>
        //[ObservableProperty]
        //private string oTTVVacuoAttach = "OP10.1";

        //#endregion

        private string name = "";
        public string Name
        {
            get { return name; }
            set { name = value; }
        }

        private string tag = "";
        public string Tag
        {
            get { return tag; }
            set { tag = value; }
        }

        private int card = 0;
        public int Card
        {
            get { return card; }
            set { card = value; }
        }
        private int bit = 0;
        public int Bit
        {
            get { return bit; }
            set { bit = value; }
        }
        private bool state;
        public bool State
        {
            get { return state; }
            set { state = value; }
        }

    }
}
