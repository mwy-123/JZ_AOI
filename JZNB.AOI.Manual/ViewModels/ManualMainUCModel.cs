using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.EFEM;
using JZNB.AOI.Controls.ViewModels.Turret;
using JZNB.AOI.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Manual.ViewModels
{
    public partial class ManualMainUCModel : ViewModelBase
    {
        /// <summary>
        /// LoadPort的ViewModel
        /// </summary>
        [ObservableProperty]
        private TurretViewModel? _TurretVM;
        public ManualMainUCModel()
        {
        }
    }
}
