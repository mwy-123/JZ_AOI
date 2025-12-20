using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Model.DbModel.Base;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Controls.ViewModels.Common
{
    public partial class CommonConfigViewModel: ViewModelBase
    {
        [ObservableProperty]
		private CommonConfigInfo? config= new CommonConfigInfo();

        public CommonConfigViewModel()
        {
            Config = GlobalData.CommonConfig.Clone();
        }
    }
}
