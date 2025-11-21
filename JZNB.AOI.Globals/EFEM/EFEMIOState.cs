using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;

namespace JZNB.AOI.Globals.EFEM
{
    public partial class EFEMIOState : ObservableObject
    {
        [ObservableProperty]
        private bool doorOpen;

        [ObservableProperty]
        private bool pressureAbnormal;

        [ObservableProperty]
        private bool vaccumAbnormal;



        private bool _LP1FoupOn;

        public bool LP1FoupOn
        {
            get { return _LP1FoupOn; }
            set
            {
                if (SetProperty(ref _LP1FoupOn, value))
                {
                    WeakReferenceMessenger.Default.Send<object, string>(value, GlobalData.TOKEN_UPDATE_FOUP);
                }
            }
        }

        private bool _LP2FoupOn;
        public bool LP2FoupOn
        {
            get { return _LP2FoupOn; }
            set
            {
                if (SetProperty(ref _LP2FoupOn, value))
                {
                    WeakReferenceMessenger.Default.Send<object, string>(value, GlobalData.TOKEN_UPDATE_FOUP);
                }
            }
        }
    }
}
