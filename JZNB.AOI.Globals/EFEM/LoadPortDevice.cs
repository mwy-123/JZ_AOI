using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using JZNB.AOI.Model;


namespace JZNB.AOI.Globals.EFEM
{
    public partial class LoadPortDevice:ObservableObject
    {

        [ObservableProperty]
        private ObservableCollection<AutoWaferInfo> wafers = new ObservableCollection<AutoWaferInfo>();

        [ObservableProperty]
        private string carrierID="";

        [ObservableProperty]
        private string mapping = "";

        [ObservableProperty]
        private string name;

        public LoadPortDevice(string name)
        {
            this.Name = name;
            this.Mapping = "0".PadLeft(25, '0');
        }


        public void UpdateWaferInfo()
        {
            if (Enum.TryParse<eLoadPort>(this.Name,out eLoadPort lp))
            {
                Wafers.Clear();
                for (int i = 0; i < 25; i++)
                {
                    if (Mapping[i] == '3')
                    {
                        Wafers.Add(new AutoWaferInfo()
                        {
                            InLoadPort = lp,
                            OutLoadPort = lp,
                            InSlot = (i + 1).ToString(),
                            OutSlot = (i + 1).ToString(),
                            IsAligned = false,
                            IsFliped = false,
                            IsLoaded = false,
                            IsUnloaded = false,
                            IsMeasured = false,
                        });
                    }

                }
            }
            
        }
    }
}
