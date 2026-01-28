using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Model.Motion;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing.Text;
using System.Linq;
using System.Reflection;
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

        #region 输入IO
        [ObservableProperty]
        private ObservableCollection<IOInfo> inputIoList = new ObservableCollection<IOInfo>();
        /// <summary>
        /// 设备安全急停
        /// </summary>
        [ObservableProperty]
        private IOInfo inDeviceSafeEMG = new IOInfo { Name = "设备安全急停", Tag = "IP0.0", Card = 0, Bit = 0 };
        /// <summary>
        /// 设备安全门
        /// </summary>
        [ObservableProperty]
        private IOInfo inDeviceSafeDoor = new IOInfo { Name = "设备安全门", Tag = "IP0.1", Card = 0, Bit = 1 };
        /// <summary>
        /// 8寸吸附真空
        /// </summary>
        [ObservableProperty]
        private IOInfo in8InchAttachVacuo = new IOInfo { Name = "8寸吸附真空", Tag = "IP0.2", Card = 0, Bit = 2 };
        /// <summary>
        /// 12寸吸附真空
        /// </summary>
        [ObservableProperty]
        private IOInfo in12InchAttachVacuo = new IOInfo { Name = "12寸吸附真空", Tag = "IP0.3", Card = 0, Bit = 3 };
        /// <summary>
        /// 顶ping吸附真空
        /// </summary>
        [ObservableProperty]
        private IOInfo inTopPinAttachVacuo = new IOInfo { Name = "顶ping吸附真空", Tag = "IP0.4", Card = 0, Bit = 4 };
        /// <summary>
        /// 8寸在位感应
        /// </summary>
        [ObservableProperty]
        private IOInfo in8InchReignSense = new IOInfo { Name = "8寸在位感应", Tag = "IP0.5", Card = 0, Bit = 5 };
        /// <summary>
        /// 12寸在位感应
        /// </summary>
        [ObservableProperty]
        private IOInfo in12InchReignSense = new IOInfo { Name = "12寸在位感应", Tag = "IP0.6", Card = 0, Bit = 6 };
        /// <summary>
        /// 顶ping气缸上到位
        /// </summary>
        [ObservableProperty]
        private IOInfo inTopPinCylUpArrive = new IOInfo { Name = "顶ping气缸上到位", Tag = "IP0.7", Card = 0, Bit = 7 };
        /// <summary>
        /// 顶ping气缸下到位
        /// </summary>
        [ObservableProperty]
        private IOInfo inTopPinCylDownArrive = new IOInfo { Name = "顶ping气缸下到位", Tag = "IP1.0", Card = 1, Bit = 0 };
        /// <summary>
        /// 大流量模块气缸伸到位
        /// </summary>
        [ObservableProperty]
        private IOInfo inBigFlowModuleCylOutArrive = new IOInfo { Name = "大流量模块气缸伸到位", Tag = "IP1.1", Card = 1, Bit = 1 };
        /// <summary>
        /// 大流量模块气缸缩到位
        /// </summary>
        [ObservableProperty]
        private IOInfo inBigFlowModuleCylBackArrive = new IOInfo { Name = "大流量模块气缸缩到位", Tag = "IP1.2", Card = 1, Bit = 2 };
        /// <summary>
        /// 大流量模块锁紧到位
        /// </summary>
        [ObservableProperty]
        private IOInfo inBigFlowModuleLockArrive = new IOInfo { Name = "大流量模块锁紧到位", Tag = "IP1.3", Card = 1, Bit = 3 };
        /// <summary>
        /// 大流量模块松开到位
        /// </summary>
        [ObservableProperty]
        private IOInfo inBigFlowModuleReleaseArrive = new IOInfo { Name = "大流量模块松开到位", Tag = "IP1.4", Card = 1, Bit = 4 };
        /// <summary>
        /// 大流量真空吸附到位
        /// </summary>
        [ObservableProperty]
        private IOInfo inBigFlowVacuoAttachArrive = new IOInfo { Name = "大流量真空吸附到位", Tag = "IP1.5", Card = 1, Bit = 5 };
        /// <summary>
        /// 离子风棒异常
        /// </summary>
        [ObservableProperty]
        private IOInfo inIonWindAbnormal = new IOInfo { Name = "离子风棒异常", Tag = "IP1.6", Card = 1, Bit = 6 };
        /// <summary>
        /// 气源正压表
        /// </summary>
        [ObservableProperty]
        private IOInfo inAirSourcePlus = new IOInfo { Name = "设备安全急停", Tag = "IP1.7", Card = 1, Bit = 7 };
        /// <summary>
        /// 气源负压表
        /// </summary>
        [ObservableProperty]
        private IOInfo inAirSourceMinus = new IOInfo { Name = "气源负压表", Tag = "IP2.0", Card = 2, Bit = 0 };
        /// <summary>
        /// 气浮台气压表
        /// </summary>
        [ObservableProperty]
        private IOInfo inAirStageAirPress = new IOInfo { Name = "气浮台气压表", Tag = "IP2.1", Card = 2, Bit = 1 };
        /// <summary>
        /// STAGE IN0 :Robot AM Retract
        /// </summary>
        [ObservableProperty]
        private IOInfo inRobotAMRetract = new IOInfo { Name = "Robot AM Retract", Tag = "IP3.0", Card = 3, Bit = 0 };
        /// <summary>
        /// 微观左门1打开
        /// </summary>
        [ObservableProperty]
        private IOInfo inMicroLeftDoor1Open = new IOInfo { Name = "微观左门1打开", Tag = "IP6.0", Card = 6, Bit = 0 };
        /// <summary>
        /// TTV晶圆在位感应
        /// </summary>
        [ObservableProperty]
        private IOInfo inTTVWaferReignSense = new IOInfo { Name = "TTV晶圆在位感应", Tag = "IP10.0", Card = 10, Bit = 0 };
        /// <summary>
        /// TTV真空吸附到位
        /// </summary>
        [ObservableProperty]
        private IOInfo inTTVVacuoAttachArrive = new IOInfo { Name = "TTV真空吸附到位", Tag = "IP10.1", Card = 10, Bit = 1 };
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
        private bool oFourColorLightBlue;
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

        #region 输出IO
        [ObservableProperty]
        private ObservableCollection<IOInfo> outputIoList = new ObservableCollection<IOInfo>();
        /// <summary>
        /// 顶ping气缸上
        /// </summary>
        [ObservableProperty]
        private IOInfo outTopPinCylUp = new IOInfo { Name = "顶ping气缸上", Tag = "OP0.0", Card = 0, Bit = 0 };

        /// <summary>
        /// 顶ping气缸下
        /// </summary>
        [ObservableProperty]
        private IOInfo outTopPinCylDown = new IOInfo { Name = "顶ping气缸下", Tag = "OP0.1", Card = 0, Bit = 1 };
        /// <summary>
        /// 8寸真空吸附
        /// </summary>
        [ObservableProperty]
        private IOInfo out8InchVacuoAttach = new IOInfo { Name = "8寸真空吸附", Tag = "OP0.2", Card = 0, Bit = 2 };
        /// <summary>
        /// 12寸真空吸附
        /// </summary>
        [ObservableProperty]
        private IOInfo out12InchVacuoAttach = new IOInfo { Name = "12寸真空吸附", Tag = "OP0.3", Card = 0, Bit = 3 };
        /// <summary>
        /// 顶ping真空吸附
        /// </summary>
        [ObservableProperty]
        private IOInfo outTopPinVacuoAttach = new IOInfo { Name = "顶ping真空吸附", Tag = "OP0.4", Card = 0, Bit = 4 };
        /// <summary>
        /// 大流量模块气缸伸
        /// </summary>
        [ObservableProperty]
        private IOInfo outBigFlowModuleCylOut = new IOInfo { Name = "大流量模块气缸伸", Tag = "OP0.5", Card = 0, Bit = 5 };
        /// <summary>
        /// 大流量模块气缸缩
        /// </summary>
        [ObservableProperty]
        private IOInfo outBigFlowModuleCylBack = new IOInfo { Name = "大流量模块气缸缩", Tag = "OP0.6", Card = 0, Bit = 6 };
        /// <summary>
        /// 大流量模块锁紧
        /// </summary>
        [ObservableProperty]
        private IOInfo outBigFlowModuleLock = new IOInfo { Name = "大流量模块锁紧", Tag = "OP0.7", Card = 0, Bit = 7 };
        /// <summary>
        /// 大流量模块松开
        /// </summary>
        [ObservableProperty]
        private IOInfo outBigFlowModuleRelease = new IOInfo { Name = "大流量模块松开", Tag = "OP1.0", Card = 1, Bit = 0 };
        /// <summary>
        /// 大流量真空吸附
        /// </summary>
        [ObservableProperty]
        private IOInfo outBigFlowVacuoAttach = new IOInfo { Name = "大流量真空吸附", Tag = "OP1.1", Card = 1, Bit = 1 };
        /// <summary>
        /// IR光源点亮
        /// </summary>
        [ObservableProperty]
        private IOInfo outIRLightSource = new IOInfo { Name = "IR光源点亮", Tag = "OP1.2", Card = 1, Bit = 2 };
        /// <summary>
        /// 可见光源点亮
        /// </summary>
        [ObservableProperty]
        private IOInfo outVisibleLightSource = new IOInfo { Name = "可见光源点亮", Tag = "OP1.3", Card = 1, Bit = 3 };
        /// <summary>
        /// XY轴飞拍切换
        /// </summary>
        [ObservableProperty]
        private IOInfo outXYAxisFlyToggled = new IOInfo { Name = "XY轴飞拍切换", Tag = "OP1.4", Card = 1, Bit = 4 };
        /// <summary>
        /// 相机飞拍/定拍切换
        /// </summary>
        [ObservableProperty]
        private IOInfo outCameraFlyOrFixedToggled = new IOInfo { Name = "相机飞拍/定拍切换", Tag = "OP1.5", Card = 1, Bit = 5 };
        /// <summary>
        /// 相机定拍触发
        /// </summary>
        [ObservableProperty]
        private IOInfo outCameraFixedTigger = new IOInfo { Name = "相机定拍触发", Tag = "OP1.6", Card = 1, Bit = 6 };
        /// <summary>
        /// 四色灯绿
        /// </summary>
        [ObservableProperty]
        private IOInfo outFourColorLightGreen = new IOInfo { Name = "四色灯绿", Tag = "OP2.0", Card = 2, Bit = 0 };
        /// <summary>
        /// 四色灯黄
        /// </summary>
        [ObservableProperty]
        private IOInfo outFourColorLightYellow = new IOInfo { Name = "四色灯黄", Tag = "OP2.1", Card = 2, Bit = 1 };
        /// <summary>
        /// 四色灯红
        /// </summary>
        [ObservableProperty]
        private IOInfo outFourColorLightRed = new IOInfo { Name = "四色灯红", Tag = "OP2.2", Card = 2, Bit = 2 };
        /// <summary>
        /// 四色灯蓝
        /// </summary>
        [ObservableProperty]
        private IOInfo outFourColorLightBlue = new IOInfo { Name = "四色灯蓝", Tag = "OP2.3", Card = 2, Bit = 3 };
        /// <summary>
        /// 四色灯蜂鸣器
        /// </summary>
        [ObservableProperty]
        private IOInfo outFourColorLightBuzzer = new IOInfo { Name = "四色灯蜂鸣器", Tag = "OP2.4", Card = 2, Bit = 4 };
        /// <summary>
        /// 安全门解锁
        /// </summary>
        [ObservableProperty]
        private IOInfo outSafeDoorUnblock = new IOInfo { Name = "安全门解锁", Tag = "OP2.5", Card = 2, Bit = 5 };
        /// <summary>
        /// EFEM IN 0 :STAGE Busy
        /// </summary>
        [ObservableProperty]
        private IOInfo outSTAGEBusy = new IOInfo { Name = "STAGE Busy", Tag = "OP3.0", Card = 3, Bit = 0 };
        /// <summary>
        /// EFEM IN 1 :Wafer Present
        /// </summary>
        [ObservableProperty]
        private IOInfo outWaferPresent = new IOInfo { Name = "Wafer Present", Tag = "OP3.1", Card = 3, Bit = 1 };
        /// <summary>
        /// EFEM IN 2 :LL Door Open
        /// </summary>
        [ObservableProperty]
        private IOInfo outLLDoorOpen = new IOInfo { Name = "LL Door Open", Tag = "OP3.2", Card = 3, Bit = 2 };
        /// <summary>
        /// 宏观平台夹子气缸夹
        /// </summary>
        [ObservableProperty]
        private IOInfo outStageClipCylClip = new IOInfo { Name = "宏观平台夹子气缸夹", Tag = "OP4.0", Card = 4, Bit = 0 };
        /// <summary>
        /// TTV轴错误清除
        /// </summary>
        [ObservableProperty]
        private IOInfo outTTVAxisErrorClear = new IOInfo { Name = "TTV轴错误清除", Tag = "OP10.0", Card = 10, Bit = 0 };
        /// <summary>
        /// TTV真空吸附
        /// </summary>
        [ObservableProperty]
        private IOInfo outTTVVacuoAttach = new IOInfo { Name = "TTV真空吸附", Tag = "OP10.1", Card = 10, Bit = 1 };

        #endregion
        public ACSIOState()
        {
            // 清空现有集合
            InputIoList.Clear();
            OutputIoList.Clear();

            // 获取类型信息
            var type = typeof(ACSIOState);

            // 获取所有公共属性
            var allProperties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);

            // 筛选出IOInfo类型的属性
            var ioInfoProperties = allProperties
                .Where(p => p.PropertyType == typeof(IOInfo))
                .ToList();

            // 分离输入和输出IO
            var inputProperties = ioInfoProperties
                .Where(p => p.Name.StartsWith("In", StringComparison.OrdinalIgnoreCase))
                .ToList();

            var outputProperties = ioInfoProperties
                .Where(p => p.Name.StartsWith("Out", StringComparison.OrdinalIgnoreCase))
                .ToList();

            // 将属性值添加到对应的集合中
            foreach (var property in inputProperties)
            {
                var ioInfo = property.GetValue(this) as IOInfo;
                if (ioInfo != null)
                {
                    InputIoList.Add(ioInfo);
                }
            }

            foreach (var property in outputProperties)
            {
                var ioInfo = property.GetValue(this) as IOInfo;
                if (ioInfo != null)
                {
                    OutputIoList.Add(ioInfo);
                }
            }
            // 排序
            SortIOCollections();
        }

        /// <summary>
        /// 通用排序方法
        /// </summary>
        private void SortIOCollections()
        {
            SortCollection(InputIoList);
            SortCollection(OutputIoList);
        }

        /// <summary>
        /// 排序方法
        /// </summary>
        private void SortCollection(ObservableCollection<IOInfo> collection)
        {
            if (collection == null || collection.Count <= 1) return;

            var sortedList = collection
                .OrderBy(item => item.Card)
                .ThenBy(item => item.Bit)
                .ToList();

            collection.Clear();
            foreach (var inputIo in sortedList)
            {
                collection.Add(inputIo);
            }
        }
    }
}
