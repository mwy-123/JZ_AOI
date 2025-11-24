using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace JZNB.AOI.Model.Base
{
    public partial class SlotInfo : ObservableObject
    {
        public SlotInfo(int slotNumber)
        {
            SlotNumber = slotNumber;
            Wafermark = slotNumber.ToString("d2");
        }
        [ObservableProperty]
        private eLoadPort inLoadPort = eLoadPort.LP1;

        [ObservableProperty]
        private eLoadPort outLoadPort = eLoadPort.LP1;

        [ObservableProperty]
        private string discription = "";

        [ObservableProperty]
        private int slotNumber;

        [ObservableProperty]
        private string? wafermark;

        [ObservableProperty]
        private string? label;

        [ObservableProperty]
        private string? waferText;

        [ObservableProperty]
        private string? toolTip;

        [ObservableProperty]
        private bool isAtCarrier;

       

        [ObservableProperty]
        private Brush? _SlotBackgroundBrush = new SolidColorBrush(Colors.White);



        private eSlotState _SlotState = eSlotState.NoWafer;

        public eSlotState SlotState
        {
            get { return _SlotState; }
            set
            {
                SetProperty(ref _SlotState, value);    
                if(value == eSlotState.InCarrier)
                {
                    IsAtCarrier = true;
                }
                Utils.InvokeOnUIThread(() =>
                {
                    SlotBackgroundBrush = GetSlotBackgroundBrushByState();
                });

            }
        }

        private Brush GetSlotBackgroundBrushByState()
        {

            switch (SlotState)
            {
                case eSlotState.InCarrier:
                    return Utils.TryFindResource("WaferInCarrierColor", Brushes.Gray);
                case eSlotState.InProcess:
                    return Utils.TryFindResource("WaferInProcessColor", Brushes.Yellow);
                case eSlotState.Processed:
                    return Utils.TryFindResource("WaferProcessedColor", Brushes.Green);
                default:
                    return Utils.TryFindResource("NoWaferColor", Brushes.White);
            }
        }
      

    }
}
