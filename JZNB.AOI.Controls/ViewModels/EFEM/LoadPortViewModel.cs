using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.Views.EFEM;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.EFEM;
using JZNB.AOI.Logging;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Service.EAP;
using JZNB.AOI.Service.EFEM;
using JZNB.AOI.Service.Motion;
using Microsoft.IdentityModel.Logging;
using OpenCvSharp;
using ScottPlot.Colormaps;
using ScottPlot.Finance;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using static System.Reflection.Metadata.BlobBuilder;

namespace JZNB.AOI.Controls.ViewModels.EFEM
{
    /// <summary>
    /// 对应LoadPort的ViewModel
    /// </summary>
    public partial class LoadPortViewModel : ViewModelBase
    {
        /// <summary>
        /// 模块名称，打印log用
        /// </summary>
        public string ModuleName { get; set; } = "LoadPort";
        /// <summary>
        /// 显示出来的槽位信息
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<SlotInfo>? slots;

        /// <summary>
        /// LoadPort
        /// </summary>
        [ObservableProperty]
        private eLoadPort loadPort;

        /// <summary>
        /// LoadPort号
        /// </summary>
        [ObservableProperty]
        private int loadPortNum;

        /// <summary>
        /// 批次号
        /// </summary>
        [ObservableProperty]
        private string? lotNo;

        /// <summary>
        /// 料盒号
        /// </summary>
        [ObservableProperty]
        private string? carrierID;

        /// <summary>
        /// Mapping数据
        /// </summary>
        [ObservableProperty]
        private string? mapping;

        /// <summary>
        /// 循环当前次数
        /// </summary>
        [ObservableProperty]
        private string? cycleNumber = "";


        BaseEFEMService efem;
        EAPService eap;
        IMotionService motion;
        public LoadPortViewModel(BaseEFEMService efem, EAPService eap, IMotionService motion)
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                EFEMDevice.EFEMIOState.LP1FoupOn = true;
                EFEMDevice.EFEMIOState.LP2FoupOn = true;
                CarrierID = "AAAAAA";
            }
            this.efem = efem;
            this.eap = eap;
            this.motion = motion;
            LotNo = "Lot_" + DateTime.Now.ToString("yyyy_MM_dd_HH_mm_ss");

            Slots = new ObservableCollection<SlotInfo>();
            for (int i = 1; i <= 25; i++)
            {
                var slot = new SlotInfo(i);
                slot.SlotState = eSlotState.NoWafer;
                Slots.Add(slot);
            }

            GlobalData.TowerState.ChangeTowerStateAction = new Action<eTowerState>(ChangeTowerState);


            WeakReferenceMessenger.Default.Register<AutoWaferInfo, string>(this, Commons.TOKEN_UPDATE_SLOT, (sender, wafer) =>
            {
                if (wafer.InLoadPort == LoadPort)
                {
                    var slot = Slots.FirstOrDefault(m => m.SlotNumber.ToString() == wafer.InSlot);
                    if (slot != null)
                    {
                        if (wafer.IsUnloaded)
                        {
                            slot.SlotState = eSlotState.Processed;
                        }
                        else if (wafer.IsLoaded)
                        {
                            slot.SlotState = eSlotState.InProcess;
                        }

                    }
                }

            });

            WeakReferenceMessenger.Default.Register<string, string>(this, Commons.TOKEN_UPDATE_LOADPORT_AFTER_CLOSED, (sender, Data) =>
            {
                UpdateLoadPortAfterClosed();
            });

            WeakReferenceMessenger.Default.Register<Tuple<int, int>, string>(this, Commons.TOKEN_UPDATE_CYCLE, (sender, data) =>
            {
                if (data.Item1 == LoadPortNum)
                {
                    CycleNumber = data.Item2.ToString();
                }

            });


            WeakReferenceMessenger.Default.Register<Tuple<string, byte>, string>(this, Commons.TOKEN_CARRIER_ACTION, (sender, data) =>
            {
                var cmd = data.Item1;
                LoadPortNum = data.Item2;
                var lp = LoadPortNum == 1 ? eLoadPort.LP1 : eLoadPort.LP2;
                LoadPort = lp;
                if (!Enum.TryParse<eCarrierAction>(cmd, out eCarrierAction action))
                {
                    var str = Utils.TryFindResource("CommandFromEAPErrorStr", "Command From EAP Error");
                    LogService.Instance.Error($"{str}", ModuleName);
                    return;
                }
                switch (action)
                {
                    case eCarrierAction.ProceedWithCarrier:
                        Load();
                        break;
                    case eCarrierAction.CancelCarrier:
                        GlobalData.CancelCarrier = true;
                        LogService.Debug($"GlobalData.CancelCarrier is {GlobalData.CancelCarrier}", ModuleName);
                       
                        if (!Commons.IsBusy)
                        {
                            Unload();
                        }
                        break;
                    case eCarrierAction.CarrierRelease:
                        GlobalData.CarrierRelease = true;
                        LogService.Debug($"GlobalData.CarrierRelease is {GlobalData.CarrierRelease}", ModuleName);
                        if (!efem.Undock(LoadPort))
                        {
                            var str1 = Utils.TryFindResource("UndockStr", "Dock");
                            var str2 = Utils.TryFindResource("FailedStr", "Failed");
                            LogService.Instance.Error($"{str1} {LoadPort} {str2}", ModuleName);
                            eap.ReportAlarm(AlarmType.DockUndockAlarm);
                            return;
                        }
                        if (!efem.Unlock(LoadPort))
                        {
                            var str1 = Utils.TryFindResource("UnlockStr", "Unlock");
                            var str2 = Utils.TryFindResource("FailedStr", "Failed");
                            LogService.Instance.Error($"{str1} {LoadPort} {str2}", ModuleName);
                            eap.ReportAlarm(AlarmType.LockUnlockAlarm);
                            return;
                        }
                        UpdateLoadPortAfterClosed();
                        eap.ReportReadyToLoad(LoadPortNum);//天车可以取走了
                        
                        break;
                }


            });

            WeakReferenceMessenger.Default.Register<Tuple<eLoadPort, string>, string>(this, Commons.TOKEN_UPDATE_CARRIER_ID, (sender, data) =>
            {
                var lp = data.Item1;
                if (lp == LoadPort)
                {
                    CarrierID = data.Item2;
                }
            });
        }

        private void ChangeTowerState(eTowerState towerState)
        {

            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"Tower State is {towerState}", ModuleName);
                var config = GlobalData.TowerConfigs.FirstOrDefault(m => m.TowerState == towerState.ToString());
                if (config != null)
                {
                    var state = Enum.Parse<eLedState>(config.RedLedState);
                    if (GlobalData.CommonConfig.EFEMEnable)
                    {
                        efem.SetTowerLed(eTowerLed.RED, state);
                    }

                    SetStageLed(eTowerLed.RED, state);

                    state = Enum.Parse<eLedState>(config.GreenLedState);
                    if (GlobalData.CommonConfig.EFEMEnable)
                    {
                        efem.SetTowerLed(eTowerLed.GREEN, state);
                    }
                    SetStageLed(eTowerLed.GREEN, state);

                    state = Enum.Parse<eLedState>(config.YellowLedState);
                    if (GlobalData.CommonConfig.EFEMEnable)
                    {
                        efem.SetTowerLed(eTowerLed.YELLOW, state);
                    }
                    SetStageLed(eTowerLed.YELLOW, state);


                    state = Enum.Parse<eLedState>(config.BlueLedState);
                    if (GlobalData.CommonConfig.EFEMEnable)
                    {
                        efem.SetTowerLed(eTowerLed.BLUE, state);
                    }
                    SetStageLed(eTowerLed.BLUE, state);

                    var buzzerState = Enum.Parse<eBuzzerState>(config.BuzzerState);
                    if (GlobalData.CommonConfig.EFEMEnable)
                    {
                        efem.SetBuzzer(buzzerState);
                    }
                    if (GlobalData.CommonConfig.ACSEnable)
                    {
                        motion.IoControl!.SetFourColorLightBuzzer(buzzerState == eBuzzerState.ON);
                    }

                }
                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name} {ex}", ModuleName);
            }



        }

        private void SetStageLed(eTowerLed led, eLedState state)
        {
            if (GlobalData.CommonConfig.ACSEnable)
            {
                switch (led)
                {
                    case eTowerLed.GREEN:
                        if (state == eLedState.ON || state == eLedState.BLINK)
                        {
                            motion.IoControl!.SetFourColorLightGreen(true);
                        }
                        else if (state == eLedState.OFF)
                        {
                            motion.IoControl!.SetFourColorLightGreen(false);
                        }
                        break;
                    case eTowerLed.RED:
                        if (state == eLedState.ON || state == eLedState.BLINK)
                        {
                            motion.IoControl!.SetFourColorLightRed(true);
                        }
                        else if (state == eLedState.OFF)
                        {
                            motion.IoControl!.SetFourColorLightRed(false);
                        }
                        break;
                    case eTowerLed.BLUE:
                        if (state == eLedState.ON || state == eLedState.BLINK)
                        {
                            motion.IoControl!.SetFourColorLightBlue(true);
                        }
                        else if (state == eLedState.OFF)
                        {
                            motion.IoControl!.SetFourColorLightBlue(false);
                        }
                        break;
                    case eTowerLed.YELLOW:
                        if (state == eLedState.ON || state == eLedState.BLINK)
                        {
                            motion.IoControl!.SetFourColorLightYellow(true);
                        }
                        else if (state == eLedState.OFF)
                        {
                            motion.IoControl!.SetFourColorLightYellow(false);
                        }
                        break;
                    default:
                        break;
                }
            }

        }


        /// <summary>
        /// 选择的槽位号
        /// </summary>
        [ObservableProperty]
        private List<SlotInfo> _SelectedSlots = new List<SlotInfo>();



        /// <summary>
        /// SelectCommand执行的动作
        /// </summary>
        /// <param name="obj"></param>
        [RelayCommand]
        public void SelectSlot(object obj)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            SelectedSlots!.Clear();
            var dg = (DataGrid)obj;
            var items = dg.SelectedItems;

            foreach (var item in items)
            {
                var slot = (SlotInfo)item;
                //if (slot.IsAtCarrier)
                //{
                //    SelectedSlots.Add(slot);
                //}
                SelectedSlots.Add(slot);

            }
            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

        }

        /// <summary>
        /// 一般判断命令是否可以执行的逻辑
        /// </summary>
        /// <returns></returns>
        private bool CanExecute()
        {
            return !Commons.IsBusy && !Commons.EAPRemote && efem.IsConnected;
        }

        /// <summary>
        /// 更新命令的状态
        /// </summary>
        protected override void NotifyCanExecute()
        {
            LoadCommand.NotifyCanExecuteChanged();
            UnloadCommand.NotifyCanExecuteChanged();
        }


        /// <summary>
        /// 上料命令的逻辑
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void Load()
        {
            Commons.IsBusy = true;
            Task.Run(() =>
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                if (LoadPort == eLoadPort.LP1 && !EFEMDevice.EFEMIOState.LP1FoupOn)
                {
                    str = Utils.TryFindResource("CannotFindFoupOnLP1Str", "Can not Find Foup on LP1");
                    LogService.Instance.Warn($"{str}", ModuleName);
                    eap.ReportAlarm(AlarmType.EFEMStateAlarm);
                    return;
                }
                else if (LoadPort == eLoadPort.LP2 && !EFEMDevice.EFEMIOState.LP2FoupOn)
                {
                    str = Utils.TryFindResource("CannotFindFoupOnLP2Str", "Can not Find Foup on LP2");
                    LogService.Instance.Warn($"{str}", ModuleName);
                    eap.ReportAlarm(AlarmType.EFEMStateAlarm);
                    return;
                }
                if (!efem.Lock(LoadPort))
                {
                    var str1 = Utils.TryFindResource("LockStr", "Lock");
                    var str2 = Utils.TryFindResource("FailedStr", "Failed");
                    LogService.Instance.Error($"{str1} {LoadPort} {str2}", ModuleName);
                    eap.ReportAlarm(AlarmType.LockUnlockAlarm);
                    return;
                }
                eap.ReportCarrierClamped(LoadPortNum, CarrierID!);
                if (!efem.Dock(LoadPort))
                {
                    var str1 = Utils.TryFindResource("DockStr", "Dock");
                    var str2 = Utils.TryFindResource("FailedStr", "Failed");
                    LogService.Instance.Error($"{str1} {LoadPort} {str2}", ModuleName);
                    eap.ReportAlarm(AlarmType.DockUndockAlarm);
                    return;
                }
                eap.ReportCarrierDocked(LoadPortNum, CarrierID!);
                if (!efem.OpenLoadPort(LoadPort))
                {
                    var str1 = Utils.TryFindResource("OpenStr", "Open");
                    var str2 = Utils.TryFindResource("FailedStr", "Failed");
                    LogService.Instance.Error($"{str1} {LoadPort} {str2}", ModuleName);
                    eap.ReportAlarm(AlarmType.OpenCloseDoorAlarm);
                    return;
                }
                eap.ReportCarrierDoorOpened(LoadPortNum, CarrierID!);
                if (!efem.GetMapping(LoadPort, out string mapping))
                {
                    var str1 = Utils.TryFindResource("GetMappingStr", "Get mapping");
                    var str2 = Utils.TryFindResource("FailedStr", "Failed");
                    LogService.Instance.Error($"{str1}: {LoadPort} {str2}", ModuleName);
                    eap.ReportAlarm(AlarmType.ReadMappingAlarm);
                    return;
                }

                if (!efem.IsMappingCorrect(mapping))
                {
                    str = Utils.TryFindResource("MappingFormatErrorStr", "Mapping format is not correct");
                    LogService.Instance.Error($"{str}", ModuleName);
                    eap.ReportAlarm(AlarmType.SlotMapVerifyAlarm);
                    eap.ReportCarrierMapFailed(LoadPortNum, CarrierID!);
                    return;
                }
                Mapping = efem.ConvertToSEMIMapping(mapping);
                eap.ReportCarrierMapAvailable(LoadPortNum, CarrierID!, Mapping);
                UpdateLoadPortDeviceByMapping();
                UpdateSlotInfoByMapping();

                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

            }).ContinueWith(t =>
            {
                Commons.IsBusy = false;
            });

        }


        /// <summary>
        /// 下料的逻辑
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void Unload()
        {
            Task.Run(() =>
            {

                Commons.IsBusy = true;
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                if (LoadPort == eLoadPort.LP1 && !EFEMDevice.EFEMIOState.LP1FoupOn)
                {
                    str = Utils.TryFindResource("CannotFindFoupOnLP1Str", "Can not Find Foup on LP1");
                    LogService.Instance.Warn($"{str}", ModuleName);
                    eap.ReportAlarm(AlarmType.EFEMStateAlarm);
                    return;
                }
                else if (LoadPort == eLoadPort.LP2 && !EFEMDevice.EFEMIOState.LP2FoupOn)
                {
                    str = Utils.TryFindResource("CannotFindFoupOnLP2Str", "Can not Find Foup on LP2");
                    LogService.Instance.Warn($"{str}", ModuleName);
                    eap.ReportAlarm(AlarmType.EFEMStateAlarm);
                    return;
                }

                if (!efem.CloseLoadPort(LoadPort))
                {
                    var str1 = Utils.TryFindResource("CloseStr", "Close");
                    var str2 = Utils.TryFindResource("FailedStr", "Failed");
                    LogService.Instance.Error($"{str1} {LoadPort} {str2}", ModuleName);
                    eap.ReportAlarm(AlarmType.OpenCloseDoorAlarm);
                    return;
                }
                if (!efem.Undock(LoadPort))
                {
                    var str1 = Utils.TryFindResource("UndockStr", "Dock");
                    var str2 = Utils.TryFindResource("FailedStr", "Failed");
                    LogService.Instance.Error($"{str1} {LoadPort} {str2}", ModuleName);
                    eap.ReportAlarm(AlarmType.DockUndockAlarm);
                    return;
                }
                if (!efem.Unlock(LoadPort))
                {
                    var str1 = Utils.TryFindResource("UnlockStr", "Unlock");
                    var str2 = Utils.TryFindResource("FailedStr", "Failed");
                    LogService.Instance.Error($"{str1} {LoadPort} {str2}", ModuleName);
                    eap.ReportAlarm(AlarmType.LockUnlockAlarm);
                    return;
                }
                CarrierID = "";
                UpdateLoadPortAfterClosed();
            }).ContinueWith(t =>
            {
                Commons.IsBusy = false;
                GlobalData.CancelCarrier = false;
                LogService.Debug($"GlobalData.CancelCarrier is {GlobalData.CancelCarrier}", ModuleName);
            });

        }

        private void UpdateLoadPortAfterClosed()
        {
            string mapping = "";
            for (int i = 0; i < 25; i++)
            {
                mapping += "1";//SEMI标准1为空
            }
            Mapping = mapping;
            UpdateLoadPortDeviceByMapping();
            UpdateSlotInfoByMapping();
        }


        /// <summary>
        /// 更新设备的Mapping信息
        /// </summary>
        public void UpdateLoadPortDeviceByMapping()
        {
            var device = LoadPort == eLoadPort.LP1 ? EFEMDevice.LP1 : EFEMDevice.LP2;
            device.Mapping = Mapping!;
            device.UpdateWaferInfo();
        }

        /// <summary>
        /// 更新界面上显示的Slot Mapping信息
        /// </summary>
        public void UpdateSlotInfoByMapping()
        {
            if (Mapping!.Length < 25)
            {
                return;
            }
            for (int i = 0; i < 25; i++)
            {
                var slot = Slots[i];
                slot.InLoadPort = LoadPort;
                slot.OutLoadPort = LoadPort;
                if (Mapping[i] == '1')
                {
                    slot.SlotState = eSlotState.NoWafer;
                }
                else if (Mapping[i] == '3')
                {
                    slot.SlotState = eSlotState.InCarrier;
                }
                else
                {
                    slot.SlotState = eSlotState.Error;
                }
            }

        }
    }
}
