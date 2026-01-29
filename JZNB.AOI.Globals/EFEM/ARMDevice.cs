using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Model;

namespace JZNB.AOI.Globals.EFEM
{
    public partial class ARMDevice:ObservableObject
    {
        [ObservableProperty]
        private string name="";

        [ObservableProperty]
        private AutoWaferInfo? wafer;

        public ARMDevice(string name)
        {
            this.Name = name;
        }
    }
}
