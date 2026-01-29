using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Model;

namespace JZNB.AOI.Globals.EFEM
{
    public partial class AlignerDevice:ObservableObject
    {
        [ObservableProperty]
        private AutoWaferInfo? wafer;


    }
}
