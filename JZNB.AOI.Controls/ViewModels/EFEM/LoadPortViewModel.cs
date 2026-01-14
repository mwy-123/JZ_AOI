using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.EFEM;
using JZNB.AOI.Logging;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Service.EFEM;
using Microsoft.IdentityModel.Logging;
using OpenCvSharp;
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


        BaseEFEMService efem;
        public LoadPortViewModel(BaseEFEMService efem)
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                EFEMDevice.EFEMIOState.LP1FoupOn = true;
                EFEMDevice.EFEMIOState.LP2FoupOn = true;
                CarrierID = "AAAAAA";
            }
            this.efem = efem;
            LotNo = "Lot_" + DateTime.Now.ToString("yyyy_MM_dd_HH_mm_ss");          

            Slots = new ObservableCollection<SlotInfo>();
            for (int i = 1; i <= 25; i++)
            {
                var slot = new SlotInfo(i);
                slot.SlotState = eSlotState.NoWafer;
                Slots.Add(slot);
            }

            GlobalData.TowerState.ChangeTowerStateAction = new Action<eTowerState>(ChangeTowerState);


            WeakReferenceMessenger.Default.Register<WaferInfo, string>(this, Commons.TOKEN_UPDATE_SLOT, (sender, wafer) =>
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


            WeakReferenceMessenger.Default.Register<Tuple<string, string, byte>, string>(this, Commons.TOKEN_OPEN_CARRIER, (sender, data) =>
            {
                var cmd = data.Item1;
                var eapCarrierID = data.Item2;
                var loadPortNum = data.Item3;
                var lp = loadPortNum == 1 ? eLoadPort.LP1 : eLoadPort.LP2;
                LoadPort = lp;
                GlobalData.EAPOpenedLoadPortNum = loadPortNum;
                if (!efem.GetCarrierID(LoadPort, out string carrierID))
                {
                    var str1 = Utils.TryFindResource("GetCarrierIDStr", "Get carrierID");
                    var str2 = Utils.TryFindResource("FailedStr", "Failed");
                    LogService.Instance.Error($"{str1} {LoadPort} {str2}", ModuleName);
                    return;
                }
                if (eapCarrierID != carrierID)
                {

                    var str = Utils.TryFindResource("CarrierIDFromEAPErrorStr", "CarrierID From EAP Error");
                    LogService.Instance.Error($"{str}", ModuleName);
                    return;
                }
                if(GlobalData.EAPCarrierIDDict.ContainsKey(loadPortNum))
                {
                    GlobalData.EAPCarrierIDDict[loadPortNum] = carrierID;
                }
                else
                {
                    GlobalData.EAPCarrierIDDict.Add(loadPortNum, carrierID);
                }

                if (!Enum.TryParse<eCarrierAction>(cmd, out eCarrierAction action))
                {
                    var str = Utils.TryFindResource("CommandFromEAPErrorStr", "Command From EAP Error");
                    LogService.Instance.Error($"{str}", ModuleName);
                    return;
                }
                Load();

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
                    efem.SetTowerLed(eTowerLed.RED, state);
                    state = Enum.Parse<eLedState>(config.GreenLedState);
                    efem.SetTowerLed(eTowerLed.GREEN, state);
                    state = Enum.Parse<eLedState>(config.YellowLedState);
                    efem.SetTowerLed(eTowerLed.YELLOW, state);
                    state = Enum.Parse<eLedState>(config.BlueLedState);
                    efem.SetTowerLed(eTowerLed.BLUE, state);
                    var buzzerState = Enum.Parse<eBuzzerState>(config.BuzzerState);
                    efem.SetBuzzer(buzzerState);
                }
                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name} {ex}", ModuleName);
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
                    return;
                }
                else if (LoadPort == eLoadPort.LP2 && !EFEMDevice.EFEMIOState.LP2FoupOn)
                {
                    str = Utils.TryFindResource("CannotFindFoupOnLP2Str", "Can not Find Foup on LP2");
                    LogService.Instance.Warn($"{str}", ModuleName);
                    return;
                }
                if (!efem.Lock(LoadPort))
                {
                    var str1 = Utils.TryFindResource("LockStr", "Lock");
                    var str2 = Utils.TryFindResource("FailedStr", "Failed");
                    LogService.Instance.Error($"{str1} {LoadPort} {str2}", ModuleName);
                    return;
                }
                if (!efem.Dock(LoadPort))
                {
                    var str1 = Utils.TryFindResource("DockStr", "Dock");
                    var str2 = Utils.TryFindResource("FailedStr", "Failed");
                    LogService.Instance.Error($"{str1} {LoadPort} {str2}", ModuleName);
                    return;
                }
                if (!efem.OpenLoadPort(LoadPort))
                {
                    var str1 = Utils.TryFindResource("OpenStr", "Open");
                    var str2 = Utils.TryFindResource("FailedStr", "Failed");
                    LogService.Instance.Error($"{str1} {LoadPort} {str2}", ModuleName);
                    return;
                }
                if (!efem.GetMapping(LoadPort, out string mapping))
                {
                    var str1 = Utils.TryFindResource("GetMappingStr", "Get mapping");
                    var str2 = Utils.TryFindResource("FailedStr", "Failed");
                    LogService.Instance.Error($"{str1}: {LoadPort} {str2}", ModuleName);
                    return;
                }
                if(!efem.IsMappingCorrect(mapping))
                {
                    str = Utils.TryFindResource("MappingFormatErrorStr", "Mapping format is not correct");
                    LogService.Instance.Error($"{str}", ModuleName);
                    return; 
                }

                Mapping = efem.ConvertToNormalMapping(mapping);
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
                    return;
                }
                else if (LoadPort == eLoadPort.LP2 && !EFEMDevice.EFEMIOState.LP2FoupOn)
                {
                    str = Utils.TryFindResource("CannotFindFoupOnLP2Str", "Can not Find Foup on LP2");
                    LogService.Instance.Warn($"{str}", ModuleName);
                    return;
                }

                if (!efem.CloseLoadPort(LoadPort))
                {
                    var str1 = Utils.TryFindResource("CloseStr", "Close");
                    var str2 = Utils.TryFindResource("FailedStr", "Failed");
                    LogService.Instance.Error($"{str1} {LoadPort} {str2}", ModuleName);
                    return;
                }
                if (!efem.Undock(LoadPort))
                {
                    var str1 = Utils.TryFindResource("UndockStr", "Dock");
                    var str2 = Utils.TryFindResource("FailedStr", "Failed");
                    LogService.Instance.Error($"{str1} {LoadPort} {str2}", ModuleName);
                    return;
                }
                if (!efem.Unlock(LoadPort))
                {
                    var str1 = Utils.TryFindResource("UnlockStr", "Unlock");
                    var str2 = Utils.TryFindResource("FailedStr", "Failed");
                    LogService.Instance.Error($"{str1} {LoadPort} {str2}", ModuleName);
                    return;
                }
                CarrierID = "";
                Mapping = "";
                for (int i = 0; i < 25; i++)
                {
                    Mapping += "0";
                }
                UpdateLoadPortDeviceByMapping();
                UpdateSlotInfoByMapping();
            }).ContinueWith(t =>
            {
                Commons.IsBusy = false;
            });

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
                if (Mapping[i] == '0')
                {
                    slot.SlotState = eSlotState.NoWafer;
                }
                else if (Mapping[i] == '1')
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
