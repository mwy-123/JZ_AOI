using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Model.DbModel.Base;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Controls.ViewModels.EFEM
{
    public partial class EFEMConfigViewModel:ViewModelBase
    {
        [ObservableProperty]
        private EFEMConfigInfo _EFEM = GlobalData.EFEM!;


        public EFEMConfigViewModel()
        {
            EFEM = GlobalData.EFEM.Clone();
        }
    }
}
