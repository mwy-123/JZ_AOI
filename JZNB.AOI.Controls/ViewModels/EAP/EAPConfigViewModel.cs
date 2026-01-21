using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Model.DbModel.EAP;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Controls.ViewModels.EAP
{
    public partial class EAPConfigViewModel:ViewModelBase
    {
        [ObservableProperty]
        private EAPConfigInfo config;

        public EAPConfigViewModel()
        {
            Config = GlobalData.EAPConfig.Clone();
        }
    }
}
