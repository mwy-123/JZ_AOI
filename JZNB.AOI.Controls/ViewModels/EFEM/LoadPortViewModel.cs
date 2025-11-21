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
using System.Windows.Controls;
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
            LotNo = "Lot_"+DateTime.Now.ToString("yyyy_MM_dd_HH_mm_ss");

            Slots = new ObservableCollection<SlotInfo>();
            for (int i = 1; i <= 25; i++)
            {
                var slot = new SlotInfo(i);
                slot.WaferVisualState = eWaferVisualState.NoWafer;
                Slots.Add(slot);
            }

            WeakReferenceMessenger.Default.Register<WaferInfo, string>(this, GlobalData.TOKEN_UPDATE_SLOT, (sender, wafer) =>
            {
                if (wafer.InLoadPort == LoadPort)
                {
                    var slot = Slots.FirstOrDefault(m => m.SlotNumber.ToString() == wafer.InSlot);
                    if (slot != null)
                    {
                        if (wafer.IsUnloaded)
                        {
                            slot.WaferVisualState = eWaferVisualState.Processed;
                        }
                        else if (wafer.IsLoaded)
                        {
                            slot.WaferVisualState = eWaferVisualState.InProcess;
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
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}",ModuleName);
            SelectedSlots.Clear();
            DataGrid dg = (DataGrid)obj;
            var items = dg.SelectedItems;

            foreach (var item in items)
            {
                var slot = (SlotInfo)item;
                SelectedSlots.Add(slot);
            }
            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

        }

        [RelayCommand]
        private void Load(object obj)
        {
            Task.Run(() =>
            {
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} Start");
                var loadPortDevice = LoadPort == eLoadPort.LP1 ? EFEMDevice.LP1 : EFEMDevice.LP2;
                if (!efem.Lock(LoadPort))
                {
                    LogService.Instance.Error($"Lock {LoadPort} failed");
                    return;
                }
                if (!efem.Dock(LoadPort))
                {
                    LogService.Instance.Error($"Dock {LoadPort} failed");
                    return;
                }
                if (!efem.OpenLoadPort(LoadPort))
                {
                    LogService.Instance.Error($"Open {LoadPort} failed");
                    return;
                }
                if (!efem.GetMapping(LoadPort, out string mapping))
                {
                    LogService.Instance.Error($"Get mapping for {LoadPort} failed");
                    return;
                }

                Mapping = mapping;
                UpdateLoadPortDeviceByMapping();
                UpdateSlotInfoByMapping();
                if (!efem.GetCarrierID(LoadPort, out string carrierID))
                {
                    LogService.Instance.Error($"Get carrierID for {LoadPort} failed");
                    return;
                }
                CarrierID = carrierID;
                loadPortDevice.CarrierID = CarrierID;
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod} End");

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
                    slot.WaferVisualState = eWaferVisualState.NoWafer;
                }
                else if (Mapping[i] == '1')
                {
                    slot.WaferVisualState = eWaferVisualState.InCarrier;
                    slot.IsAtCarrier = true;
                }
                else
                {
                    slot.WaferVisualState = eWaferVisualState.Error;
                }
            }

        }
    }
}
