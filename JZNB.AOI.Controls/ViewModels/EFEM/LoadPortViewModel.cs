using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using JZNB.AOI.Model.Base;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Reflection.Metadata.BlobBuilder;

namespace JZNB.AOI.Controls.ViewModels.EFEM
{
    public partial class LoadPortViewModel : ViewModelBase
    {
        [ObservableProperty]
        private ObservableCollection<SlotInfo>? _Slots;

        [ObservableProperty]
        private eLoadPort _LoadPort;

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
    }
}
