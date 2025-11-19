using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Base;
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
        public LoadPortViewModel()
        {
            LotNo = "Lot_"+DateTime.Now.ToString("yyyy_MM_dd_HH_mm_ss");

            Slots = new ObservableCollection<SlotInfo>();
            for (int i = 1; i <= 25; i++)
            {
                var slot = new SlotInfo(i);
                slot.WaferVisualState = eWaferVisualState.NoWafer;
                Slots.Add(slot);
            }
        }


        /// <summary>
        /// 选择的槽位号
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<SlotInfo> _SelectedSlots = new ObservableCollection<SlotInfo>();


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
    }
}
