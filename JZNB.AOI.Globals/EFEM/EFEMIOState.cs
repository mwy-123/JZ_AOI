using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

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

        [ObservableProperty]
        private bool eMOOccur;



        private bool _LP1FoupOn;

        public bool LP1FoupOn
        {
            get { return _LP1FoupOn; }
            set
            {                
                if (SetProperty(ref _LP1FoupOn, value))
                {                   
                    WeakReferenceMessenger.Default.Send<Tuple<int, bool>, string>(new Tuple<int, bool>(1, value), Commons.TOKEN_UPDATE_FOUP);
                    if (value || LP2FoupOn)
                    {
                        GlobalData.TowerState.FoupOn = true;
                        LogService.Instance.Debug($"GlobalData.TowerState.FoupOn is {GlobalData.TowerState.FoupOn}");
                    }
                    else if (!value && !LP2FoupOn)
                    {
                        GlobalData.TowerState.FoupOff = true;
                        LogService.Instance.Debug($"GlobalData.TowerState.FoupOff is {GlobalData.TowerState.FoupOff}");
                    }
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
                    WeakReferenceMessenger.Default.Send<Tuple<int, bool>, string>(new Tuple<int, bool>(2, value), Commons.TOKEN_UPDATE_FOUP);

                    if (value || LP2FoupOn)
                    {
                        GlobalData.TowerState.FoupOn = true;
                        LogService.Instance.Debug($"GlobalData.TowerState.FoupOn is {GlobalData.TowerState.FoupOn}");
                    }
                    else if (!value && !LP2FoupOn)
                    {
                        GlobalData.TowerState.FoupOff = true;
                        LogService.Instance.Debug($"GlobalData.TowerState.FoupOff is {GlobalData.TowerState.FoupOff}");
                    }
                }

            }
        }
    }
}
