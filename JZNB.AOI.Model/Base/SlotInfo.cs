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
        private int cycle = 1;

        [ObservableProperty]
        private string? toolTip;

        private bool isAtCarrier;

        public bool IsAtCarrier
        {
            get { return isAtCarrier; }
            set
            {
                if (value == isAtCarrier)
                {
                    return;
                }

                isAtCarrier = value;
                OnPropertyChanged();

                WaferBackgroundBrush = GetWaferBackgroundBrushByState();
            }
        }

        [ObservableProperty]
        private Brush? waferBackgroundBrush = new SolidColorBrush(Colors.Yellow);

        private eWaferVisualState _WaferVisualState = eWaferVisualState.NoWafer;

        public eWaferVisualState WaferVisualState
        {
            get { return _WaferVisualState; }
            set
            {
                SetProperty(ref _WaferVisualState, value);
                Application.Current.Dispatcher.Invoke(() =>
                {
                    WaferBackgroundBrush = GetWaferBackgroundBrushByState();
                });

            }
        }

        private Brush GetWaferBackgroundBrushByState()
        {
            switch (WaferVisualState)
            {
                case eWaferVisualState.InCarrier:
                    return Utils.TryFindResource("WaferInCarrierColor", Brushes.Gray);
                case eWaferVisualState.InProcess:
                    return Utils.TryFindResource("WaferInProcessColor", Brushes.Yellow);
                case eWaferVisualState.Processed:
                    return Utils.TryFindResource("WaferProcessedColor", Brushes.Green);
                default:
                    return Utils.TryFindResource("NoWaferColor", Brushes.White);
            }
        }
      

    }
}
