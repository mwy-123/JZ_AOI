using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.EFEM;
using JZNB.AOI.Globals.Motion;
using JZNB.AOI.Globals.Turret;
using JZNB.AOI.Model.Motion;
using JZNB.AOI.Service.Motion;
using System;
using System.Collections;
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


        private bool isTask = false;

        private string OffColor = "Gray";

        private string logModule = "InOutViewModel";

        /// <summary>
        /// 显示IO状态
        /// </summary>
        [ObservableProperty]
        private ACSIOState iOState;
        #endregion

        IMotionService motion;

        [RelayCommand]
        public void SetOutSignal(object ioParam)
        {
            if (!(ioParam is IOInfo))
            {
                LogService.Info($"IO输出信息获取异常", logModule);
                return;
            }
            if (motion == null || !GlobalData.CommonConfig.ACSEnable || !motion!.IsConnected) return;
            IOInfo? ioInfo = ioParam as IOInfo;
            try
            {
                Task.Run(() =>
                {
                    int card = ioInfo!.Card;
                    int bit = ioInfo.Bit;
                    bool value = !motion.ReadOutputBit(card, bit);
                    motion.WriteOutputBit(card, bit, value);
                });
            }
            catch (Exception ex)
            {
                LogService.Info($"设置IO输出:{ioInfo!.Name}异常", logModule);
            }


        }


        /// <summary>
        /// 构造函数 初始化数据
        /// </summary>
        public InOutViewModel(IMotionService motion, ACSIOState acsIOState)
        {
            this.motion = motion;
            IOState = acsIOState;

            //UpdataIo();
        }

        //public void UpdataIo()
        //{
        //    if (motion == null || !GlobalData.CommonConfig.ACSEnable || !motion!.IsConnected) return;
        //    try
        //    {
        //        Task.Run(() =>
        //        {
        //            #region 输入
        //            int data = 0;
        //            while (data != -999)
        //            {
        //                data = motion.ReadAllInputBit(0);
        //                if (data != -999)
        //                {
        //                    IOState.IDeviceSafeEMG = (data >> Convert.ToInt32(IOInfo.IDeviceSafeEMG.Split('.')[1]) & 0x01) == 1;
        //                    IOState.IDeviceSafeDoor = (data >> Convert.ToInt32(IOInfo.IDeviceSafeDoor.Split('.')[1]) & 0x01) == 1;
        //                    IOState.I8InchAttachVacuo = (data >> Convert.ToInt32(IOInfo.I8InchAttachVacuo.Split('.')[1]) & 0x01) == 1;
        //                    IOState.I12InchAttachVacuo = (data >> Convert.ToInt32(IOInfo.I12InchAttachVacuo.Split('.')[1]) & 0x01) == 1;
        //                    IOState.ITopPinAttachVacuo = (data >> Convert.ToInt32(IOInfo.ITopPinAttachVacuo.Split('.')[1]) & 0x01) == 1;
        //                    IOState.I8InchReignSense = (data >> Convert.ToInt32(IOInfo.I8InchReignSense.Split('.')[1]) & 0x01) == 1;
        //                    IOState.I12InchReignSense = (data >> Convert.ToInt32(IOInfo.I12InchReignSense.Split('.')[1]) & 0x01) == 1;
        //                    IOState.ITopPinCylUpArrive = (data >> Convert.ToInt32(IOInfo.ITopPinCylUpArrive.Split('.')[1]) & 0x01) == 1;
        //                }
        //                data = motion.ReadAllInputBit(1);
        //                if (data != -999)
        //                {
        //                    IOState.ITopPinCylDownArrive = (data >> Convert.ToInt32(IOInfo.ITopPinCylDownArrive.Split('.')[1]) & 0x01) == 1;
        //                    IOState.IBigFlowModuleCylOutArrive = (data >> Convert.ToInt32(IOInfo.IBigFlowModuleCylOutArrive.Split('.')[1]) & 0x01) == 1;
        //                    IOState.IBigFlowModuleCylBackArrive = (data >> Convert.ToInt32(IOInfo.IBigFlowModuleCylBackArrive.Split('.')[1]) & 0x01) == 1;
        //                    IOState.IBigFlowModuleLockArrive = (data >> Convert.ToInt32(IOInfo.IBigFlowModuleLockArrive.Split('.')[1]) & 0x01) == 1;
        //                    IOState.IBigFlowModuleReleaseArrive = (data >> Convert.ToInt32(IOInfo.IBigFlowModuleReleaseArrive.Split('.')[1]) & 0x01) == 1;
        //                    IOState.IBigFlowVacuoAttachArrive = (data >> Convert.ToInt32(IOInfo.IBigFlowVacuoAttachArrive.Split('.')[1]) & 0x01) == 1;
        //                    IOState.IIonWindAbnormal = (data >> Convert.ToInt32(IOInfo.IIonWindAbnormal.Split('.')[1]) & 0x01) == 1;
        //                    IOState.IAirSourcePlus = (data >> Convert.ToInt32(IOInfo.IAirSourcePlus.Split('.')[1]) & 0x01) == 1;
        //                }
        //                data = motion.ReadAllInputBit(2);
        //                if (data != -999)
        //                {
        //                    IOState.IAirSourceMinus = (data >> Convert.ToInt32(IOInfo.IAirSourceMinus.Split('.')[1]) & 0x01) == 1;
        //                    IOState.IAirStageAirPress = (data >> Convert.ToInt32(IOInfo.IAirStageAirPress.Split('.')[1]) & 0x01) == 1;
        //                }
        //                data = motion.ReadAllInputBit(3);
        //                if (data != -999)
        //                {
        //                    IOState.IRobotAMRetract = (data >> Convert.ToInt32(IOInfo.IRobotAMRetract.Split('.')[1]) & 0x01) == 1;
        //                }
        //                data = motion.ReadAllInputBit(6);
        //                if (data != -999)
        //                {
        //                    IOState.IMicroLeftDoor1Open = (data >> Convert.ToInt32(IOInfo.IMicroLeftDoor1Open.Split('.')[1]) & 0x01) == 1;
        //                }
        //                data = motion.ReadAllInputBit(10);
        //                if (data != -999)
        //                {
        //                    IOState.ITTVWaferReignSense = (data >> Convert.ToInt32(IOInfo.ITTVWaferReignSense.Split('.')[1]) & 0x01) == 1;
        //                    IOState.ITTVVacuoAttachArrive = (data >> Convert.ToInt32(IOInfo.ITTVVacuoAttachArrive.Split('.')[1]) & 0x01) == 1;
        //                }
        //                Task.Delay(100).Wait();
        //            }
        //            LogService.Warn("刷新输入IO异常，退出输入IO刷新", logModule);
        //            #endregion

        //        });
        //        Task.Run(() =>
        //        {
        //            int data = 0;
        //            while (data != -999)
        //            {
        //                #region 输出
        //                data = motion.ReadAllOutputBit(0);
        //                if (data != -999)
        //                {
        //                    IOState.OTopPinCylUp = (data >> Convert.ToInt32(IOInfo.OTopPinCylUp.Split('.')[1]) & 0x01) == 1;
        //                    IOState.OTopPinCylDown = (data >> Convert.ToInt32(IOInfo.OTopPinCylDown.Split('.')[1]) & 0x01) == 1;
        //                    IOState.O8InchVacuoAttach = (data >> Convert.ToInt32(IOInfo.O8InchVacuoAttach.Split('.')[1]) & 0x01) == 1;
        //                    IOState.O12InchVacuoAttach = (data >> Convert.ToInt32(IOInfo.O12InchVacuoAttach.Split('.')[1]) & 0x01) == 1;
        //                    IOState.OTopPinVacuoAttach = (data >> Convert.ToInt32(IOInfo.OTopPinVacuoAttach.Split('.')[1]) & 0x01) == 1;
        //                    IOState.OBigFlowModuleCylOut = (data >> Convert.ToInt32(IOInfo.OBigFlowModuleCylOut.Split('.')[1]) & 0x01) == 1;
        //                    IOState.OBigFlowModuleCylBack = (data >> Convert.ToInt32(IOInfo.OBigFlowModuleCylBack.Split('.')[1]) & 0x01) == 1;
        //                    IOState.OBigFlowModuleLock = (data >> Convert.ToInt32(IOInfo.OBigFlowModuleLock.Split('.')[1]) & 0x01) == 1;
        //                }

        //                data = motion.ReadAllOutputBit(1);
        //                if (data != -999)
        //                {
        //                    IOState.OBigFlowModuleRelease = (data >> Convert.ToInt32(IOInfo.OBigFlowModuleRelease.Split('.')[1]) & 0x01) == 1;
        //                    IOState.OBigFlowVacuoAttach = (data >> Convert.ToInt32(IOInfo.OBigFlowVacuoAttach.Split('.')[1]) & 0x01) == 1;
        //                    IOState.OIRLightSource = (data >> Convert.ToInt32(IOInfo.OIRLightSource.Split('.')[1]) & 0x01) == 1;
        //                    IOState.OVisibleLightSource = (data >> Convert.ToInt32(IOInfo.OVisibleLightSource.Split('.')[1]) & 0x01) == 1;
        //                    IOState.OXYAxisFlyToggled = (data >> Convert.ToInt32(IOInfo.OXYAxisFlyToggled.Split('.')[1]) & 0x01) == 1;
        //                    IOState.OCameraFlyOrFixedToggled = (data >> Convert.ToInt32(IOInfo.OCameraFlyOrFixedToggled.Split('.')[1]) & 0x01) == 1;
        //                    IOState.OCameraFixedTigger = (data >> Convert.ToInt32(IOInfo.OCameraFixedTigger.Split('.')[1]) & 0x01) == 1;
        //                }

        //                data = motion.ReadAllOutputBit(2);
        //                if (data != -999)
        //                {
        //                    IOState.OFourColorLightGreen = (data >> Convert.ToInt32(IOInfo.OFourColorLightGreen.Split('.')[1]) & 0x01) == 1;
        //                    IOState.OFourColorLightYellow = (data >> Convert.ToInt32(IOInfo.OFourColorLightYellow.Split('.')[1]) & 0x01) == 1;
        //                    IOState.OFourColorLightRed = (data >> Convert.ToInt32(IOInfo.OFourColorLightRed.Split('.')[1]) & 0x01) == 1;
        //                    IOState.OFourColorLightBlue = (data >> Convert.ToInt32(IOInfo.OFourColorLightBlue.Split('.')[1]) & 0x01) == 1;
        //                    IOState.OFourColorLightBuzzer = (data >> Convert.ToInt32(IOInfo.OFourColorLightBuzzer.Split('.')[1]) & 0x01) == 1;
        //                    IOState.OSafeDoorUnblock = (data >> Convert.ToInt32(IOInfo.OSafeDoorUnblock.Split('.')[1]) & 0x01) == 1;
        //                }

        //                data = motion.ReadAllOutputBit(3);
        //                if (data != -999)
        //                {
        //                    IOState.OSTAGEBusy = (data >> Convert.ToInt32(IOInfo.OSTAGEBusy.Split('.')[1]) & 0x01) == 1;
        //                    IOState.OWaferPresent = (data >> Convert.ToInt32(IOInfo.OWaferPresent.Split('.')[1]) & 0x01) == 1;
        //                    IOState.OLLDoorOpen = (data >> Convert.ToInt32(IOInfo.OLLDoorOpen.Split('.')[1]) & 0x01) == 1;
        //                }

        //                data = motion.ReadAllOutputBit(4);
        //                if (data != -999)
        //                {
        //                    IOState.OStageClipCylClip = (data >> Convert.ToInt32(IOInfo.OStageClipCylClip.Split('.')[1]) & 0x01) == 1;
        //                }

        //                data = motion.ReadAllOutputBit(10);
        //                if (data != -999)
        //                {
        //                    IOState.OTTVAxisErrorClear = (data >> Convert.ToInt32(IOInfo.OTTVAxisErrorClear.Split('.')[1]) & 0x01) == 1;
        //                    IOState.OTTVVacuoAttach = (data >> Convert.ToInt32(IOInfo.OTTVVacuoAttach.Split('.')[1]) & 0x01) == 1;
        //                }

        //                Task.Delay(100).Wait();
        //                #endregion
        //            }
        //            LogService.Warn("刷新输出IO异常，退出输出IO刷新", logModule);
        //        });
        //    }
        //    catch (Exception)
        //    {
        //        LogService.Warn("刷新IO异常，退出线程", "InOutViewModel");
        //    }

        //}
        [RelayCommand]
        public void Unloaded()
        {
            isTask = false;
        }
        [RelayCommand]
        public void Load()
        {
            try
            {
                if (motion == null || !GlobalData.CommonConfig.ACSEnable || !motion!.IsConnected || isTask) return;

                isTask = true;
                Task.Run(() =>
                {
                    #region 输入
                    int data = 0;
                    while (isTask && data != -999)
                    {
                        int card = -1;
                        foreach (IOInfo ioInfo in IOState.InputIoList)
                        {
                            if (card != ioInfo.Card)
                            {
                                card = ioInfo.Card;
                                data = motion.ReadAllInputBit(ioInfo.Card);
                            }
                            if (data == -999)
                            {
                                LogService.Info($"刷新输入IO异常卡号:{card}", logModule);
                                continue;
                            }
                            ioInfo.State = (data >> ioInfo.Bit & 0x01) == 1;
                        }
                        Task.Delay(100).Wait();
                    }
                   
                    #endregion
                });

                Task.Run(() =>
                {
                    #region 输出
                    int data = 0;
                    while (isTask && data != -999)
                    {
                        int card = -1;
                        foreach (IOInfo ioInfo in IOState.OutputIoList)
                        {
                            if (card != ioInfo.Card)
                            {
                                card = ioInfo.Card;
                                data = motion.ReadAllOutputBit(ioInfo.Card);
                            }
                            if (data == -999)
                            {
                                LogService.Info($"刷新输出IO异常卡号:{card}", logModule);
                                continue;
                            }
                            ioInfo.State = (data >> ioInfo.Bit & 0x01) == 1;
                        }
                        Task.Delay(100).Wait();

                    }
                    
                    #endregion
                });
            }
            catch (Exception ex)
            {
                isTask = false;
                LogService.Warn("刷新IO异常，退出线程", "InOutViewModel");
            }
        }

    }

}
