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
        public string ModuleName { get; set; } = "LoadPort";
        /// <summary>
        /// 显示出来的槽位信息
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<SlotInfo>? _Slots;

        /// <summary>
        /// LoadPort
        /// </summary>
        [ObservableProperty]
        private eLoadPort _LoadPort;

        /// <summary>
        /// 批次号
        /// </summary>
        [ObservableProperty]
        private string? _LotNo;

        /// <summary>
        /// 料盒号
        /// </summary>
        [ObservableProperty]
        private string? _CarrierID;

        /// <summary>
        /// Mapping数据
        /// </summary>
        [ObservableProperty]
        private string? _Mapping;


        IEfemService efem;
        public LoadPortViewModel(IEfemService efem)
        {
            this.efem = efem;
            LotNo = "Lot_" + DateTime.Now.ToString("yyyy_MM_dd_HH_mm_ss");

            Slots = new ObservableCollection<SlotInfo>();
            for (int i = 1; i <= 25; i++)
            {
                var slot = new SlotInfo(i);
                slot.SlotState = eSlotState.NoWafer;
                Slots.Add(slot);
            }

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
                if (slot.IsAtCarrier)
                {
                    SelectedSlots.Add(slot);
                }
               
            }
            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

        }

        private bool CanExecute()
        {
            return !Commons.IsBusy && !Commons.EAPConnected && efem.IsConnected;
        }


        protected override void NotifyCanExecute()
        {
            LoadCommand.NotifyCanExecuteChanged();
            UnloadCommand.NotifyCanExecuteChanged();
        }

      

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void Load()
        {
            Commons.IsBusy = true;
            Task.Run(() =>
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                var loadPortDevice = LoadPort == eLoadPort.LP1 ? EFEMDevice.LP1 : EFEMDevice.LP2;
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

                Mapping = mapping;
                UpdateLoadPortDeviceByMapping();
                UpdateSlotInfoByMapping();
                if (!efem.GetCarrierID(LoadPort, out string carrierID))
                {
                    var str1 = Utils.TryFindResource("GetCarrierIDStr", "Get carrierID");
                    var str2 = Utils.TryFindResource("FailedStr", "Failed");
                    LogService.Instance.Error($"{str1} {LoadPort} {str2}", ModuleName);
                    return;
                }
                CarrierID = carrierID;
                loadPortDevice.CarrierID = CarrierID;
                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

            }).ContinueWith(t =>
            {
                Commons.IsBusy = false;
            });

        }

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void Unload()
        {
            Task.Run(() =>
            {
                Commons.IsBusy = true;
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                var loadPortDevice = LoadPort == eLoadPort.LP1 ? EFEMDevice.LP1 : EFEMDevice.LP2;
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
            }).ContinueWith(t =>
            {
                Commons.IsBusy = false;
            });

        }

        public void UpdateLoadPortDeviceByMapping()
        {
            var device = LoadPort == eLoadPort.LP1 ? EFEMDevice.LP1 : EFEMDevice.LP2;
            device.Mapping = Mapping!;
            device.UpdateWaferInfo();
        }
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
