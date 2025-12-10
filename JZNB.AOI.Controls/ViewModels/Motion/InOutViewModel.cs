using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Globals.EFEM;
using JZNB.AOI.Globals.Motion;
using JZNB.AOI.Model.Motion;
using JZNB.AOI.Service.Motion;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Net.NetworkInformation;
using System.Printing;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;

namespace JZNB.AOI.Controls.ViewModels.Motion
{
    public partial class InOutViewModel : ViewModelBase
    {

        #region 变量

        /// <summary>
        /// 输入个数
        /// </summary>
        private int inCount = 64;
        /// <summary>
        /// 输出个数
        /// </summary>
        private int outCount = 64;

        private string onColor = "#FF0AEF38";
        private string OffColor = "Gray";

        /// <summary>
        /// 输入信号
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<string> _InSignal = new ObservableCollection<string>();

        public IOInfo IOInfo { get; }

        /// <summary>
        /// 输出信号
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<string> _OutSignal = new ObservableCollection<string>();
        /// <summary>
        /// 显示IO状态
        /// </summary>
        public ACSIOState IOState { get; set; }
        #endregion

        IMotionService motion;

        [RelayCommand]
        public void SetOutSignal(string strBit)
        {
            Task.Run(() =>
            {
                int card = Convert.ToInt32(strBit.Split('.')[0]);
                int bit = Convert.ToInt32(strBit.Split('.')[1]);
                bool value = !motion.ReadOutputBit(card,bit);
                motion.WriteOutputBit(card, bit, value);
            });

        }


        /// <summary>
        /// 构造函数 初始化数据
        /// </summary>
        public InOutViewModel(IMotionService motion)
        {
            this.motion = motion;
            IOState = new ACSIOState();
            IOInfo = new IOInfo();
            for (int i = 0; i < inCount; i++)
            {
                InSignal.Add(OffColor);

            }
            for (int i = 0; i < outCount; i++)
            {
                OutSignal.Add(OffColor);
            }
            UpdataIo();
        }

        public void UpdataIo()
        {
            try
            {
                Task.Run(() =>
                {
                    #region 输入
                    while (true)
                    {
                        if (motion != null)
                        {
                            int data = motion.ReadAllInputBit(0);
                            IOState.IDeviceSafeEMG = (data >> Convert.ToInt32(IOInfo.IDeviceSafeEMG.Split('.')[1]) & 0x01) == 1;
                            IOState.IDeviceSafeDoor = (data >> Convert.ToInt32(IOInfo.IDeviceSafeDoor.Split('.')[1]) & 0x01) == 1;
                            IOState.I8InchAttachVacuo = (data >> Convert.ToInt32(IOInfo.I8InchAttachVacuo.Split('.')[1]) & 0x01) == 1;
                            IOState.I12InchAttachVacuo = (data >> Convert.ToInt32(IOInfo.I12InchAttachVacuo.Split('.')[1]) & 0x01) == 1;
                            IOState.ITopPinAttachVacuo = (data >> Convert.ToInt32(IOInfo.ITopPinAttachVacuo.Split('.')[1]) & 0x01) == 1;
                            IOState.I8InchReignSense = (data >> Convert.ToInt32(IOInfo.I8InchReignSense.Split('.')[1]) & 0x01) == 1;
                            IOState.I12InchReignSense = (data >> Convert.ToInt32(IOInfo.I12InchReignSense.Split('.')[1]) & 0x01) == 1;
                            IOState.ITopPinCylUpArrive = (data >> Convert.ToInt32(IOInfo.ITopPinCylUpArrive.Split('.')[1]) & 0x01) == 1;
                            //data = motion.ReadAllInputBit(1);
                            //IOState.InPingCylDownArrive = (data >> Convert.ToInt32(IOInfo.InPingCylDownArrive.Split('.')[1]) & 0x01) == 1 ;
                            //IOState.InFlowCylOutArrive = (data >> Convert.ToInt32(IOInfo.InFlowCylOutArrive.Split('.')[1]) & 0x01) == 1 ;
                            //IOState.InFlowCylBackArrive = (data >> Convert.ToInt32(IOInfo.InFlowCylBackArrive.Split('.')[1]) & 0x01) == 1;
                            //IOState.InFlowModuleLockArrive = (data >> Convert.ToInt32(IOInfo.InFlowModuleLockArrive.Split('.')[1]) & 0x01) == 1 ;
                            //IOState.InFlowModuleReleaseArrive = (data >> Convert.ToInt32(IOInfo.InFlowModuleReleaseArrive.Split('.')[1]) & 0x01) == 1 ;
                            //IOState.InFlowVacuoAdsorbArrive = (data >> Convert.ToInt32(IOInfo.InFlowVacuoAdsorbArrive.Split('.')[1]) & 0x01) == 1 ;
                            //IOState.InIonWindAbnormal = (data >> Convert.ToInt32(IOInfo.InIonWindAbnormal.Split('.')[1]) & 0x01) == 1 ;
                            //IOState.InAirSourcePlus = (data >> Convert.ToInt32(IOInfo.InAirSourcePlus.Split('.')[1]) & 0x01) == 1 ;
                            //data = motion.ReadAllInputBit(2);
                            //IOState.InAirSourceMinus = (data >> Convert.ToInt32(IOInfo.InAirSourceMinus.Split('.')[1]) & 0x01) == 1 ;
                            //IOState.InAirStageAirPress = (data >> Convert.ToInt32(IOInfo.InAirStageAirPress.Split('.')[1]) & 0x01) == 1 ;
                            //data = motion.ReadAllInputBit(3);
                            //IOState.InRobotAMRetract = (data >> Convert.ToInt32(IOInfo.InRobotAMRetract.Split('.')[1]) & 0x01) == 1 ;
                            //data = motion.ReadAllInputBit(6);
                            //IOState.InMicroLeftDoor1Open = (data >> Convert.ToInt32(IOInfo.InMicroLeftDoor1Open.Split('.')[1]) & 0x01) == 1;
                            //data = motion.ReadAllInputBit(10);
                            //IOState.InTTVWaferReignSense = (data >> Convert.ToInt32(IOInfo.InTTVWaferReignSense.Split('.')[1]) & 0x01) == 1 ;
                            //IOState.InTTVVacuoAdsorbArrive = (data >> Convert.ToInt32(IOInfo.InTTVVacuoAdsorbArrive.Split('.')[1]) & 0x01) == 1 ;
                        }
                        Task.Delay(100).Wait();
                    }

                    #endregion

                });
                Task.Run(() =>
                {
                    while (true)
                    {
                        #region 输出
                        if (motion != null)
                        {
                            int data = motion.ReadAllOutputBit(0);
                            IOState.OTopPinCylUp = (data >> Convert.ToInt32(IOInfo.OTopPinCylUp.Split('.')[1]) & 0x01) == 1;
                            IOState.OTopPinCylDown = (data >> Convert.ToInt32(IOInfo.OTopPinCylDown.Split('.')[1]) & 0x01) == 1;
                            IOState.O8InchVacuoAttach = (data >> Convert.ToInt32(IOInfo.O8InchVacuoAttach.Split('.')[1]) & 0x01) == 1;
                            IOState.O12InchVacuoAttach = (data >> Convert.ToInt32(IOInfo.O12InchVacuoAttach.Split('.')[1]) & 0x01) == 1;
                            IOState.OTopPinVacuoAttach = (data >> Convert.ToInt32(IOInfo.OTopPinVacuoAttach.Split('.')[1]) & 0x01) == 1;
                            IOState.OBigFlowModuleCylOut = (data >> Convert.ToInt32(IOInfo.OBigFlowModuleCylOut.Split('.')[1]) & 0x01) == 1;
                            IOState.OBigFlowModuleCylBack = (data >> Convert.ToInt32(IOInfo.OBigFlowModuleCylBack.Split('.')[1]) & 0x01) == 1;
                            IOState.OBigFlowModuleLock = (data >> Convert.ToInt32(IOInfo.OBigFlowModuleLock.Split('.')[1]) & 0x01) == 1;
                            //data = motion.ReadAllOutputBit(1);
                            //IOState.OutFlowModuleRelease = (data >> Convert.ToInt32(IOInfo.OutFlowModuleRelease.Split('.')[1]) & 0x01) == 1 ;
                            //IOState.OutFlowVacuoAdsorb = (data >> Convert.ToInt32(IOInfo.OutFlowVacuoAdsorb.Split('.')[1]) & 0x01) == 1 ;
                            //IOState.OutIRLightSource = (data >> Convert.ToInt32(IOInfo.OutIRLightSource.Split('.')[1]) & 0x01) == 1 ;
                            //IOState.OutVisibleLightSource = (data >> Convert.ToInt32(IOInfo.OutVisibleLightSource.Split('.')[1]) & 0x01) == 1 ;
                            //IOState.OutXYAxisFlyToggle = (data >> Convert.ToInt32(IOInfo.OutXYAxisFlyToggle.Split('.')[1]) & 0x01) == 1 ;
                            //IOState.OutCameraModeChange = (data >> Convert.ToInt32(IOInfo.OutCameraModeChange.Split('.')[1]) & 0x01) == 1 ;
                            //IOState.OutCameraFixedTigger = (data >> Convert.ToInt32(IOInfo.OutCameraFixedTigger.Split('.')[1]) & 0x01) == 1 ;
                            //data = motion.ReadAllOutputBit(2);
                            //IOState.OutFourColorLightGreen = (data >> Convert.ToInt32(IOInfo.OutFourColorLightGreen.Split('.')[1]) & 0x01) == 1;
                            //IOState.OutFourColorLightYellow = (data >> Convert.ToInt32(IOInfo.OutFourColorLightYellow.Split('.')[1]) & 0x01) == 1;
                            //IOState.OutFourColorLightRed = (data >> Convert.ToInt32(IOInfo.OutFourColorLightRed.Split('.')[1]) & 0x01) == 1 ;
                            //IOState.OutFourColorLightBlue = (data >> Convert.ToInt32(IOInfo.OutFourColorLightBlue.Split('.')[1]) & 0x01) == 1 ;
                            //IOState.OutFourColorLightBuzzer = (data >> Convert.ToInt32(IOInfo.OutFourColorLightBuzzer.Split('.')[1]) & 0x01) == 1 ;
                            //IOState.OutSafeDoorUnblock = (data >> Convert.ToInt32(IOInfo.OutSafeDoorUnblock.Split('.')[1]) & 0x01) == 1;

                            //data = motion.ReadAllOutputBit(3);
                            //IOState.OutSTAGEBusy = (data >> Convert.ToInt32(IOInfo.OutSTAGEBusy.Split('.')[1]) & 0x01) == 1 ;
                            //IOState.OutWaferPresent = (data >> Convert.ToInt32(IOInfo.OutWaferPresent.Split('.')[1]) & 0x01) == 1 ;
                            //IOState.OutLLDoorOpen = (data >> Convert.ToInt32(IOInfo.OutLLDoorOpen.Split('.')[1]) & 0x01) == 1 ;

                            //data = motion.ReadAllOutputBit(4);
                            //IOState.OutStageClipCyl = (data >> Convert.ToInt32(IOInfo.OutStageClipCyl.Split('.')[1]) & 0x01) == 1;
                            //data = motion.ReadAllOutputBit(10);
                            //IOState.OutTTVVacuoAdsorb = (data >> Convert.ToInt32(IOInfo.OutTTVVacuoAdsorb.Split('.')[1]) & 0x01) == 1 ;
                            //IOState.OutTTVAxisErrorClear = (data >> Convert.ToInt32(IOInfo.OutTTVAxisErrorClear.Split('.')[1]) & 0x01) == 1 ;
                        }
                        Task.Delay(100).Wait();
                        #endregion
                    }

                });
            }
            catch (Exception)
            {
                LogService.Info("刷新IO异常，退出线程");
                throw;
            }

        }

    }
}
