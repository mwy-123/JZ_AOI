using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Model.WarpageAndTTV;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Controls.ViewModels.Data
{
    public partial class WarpageDataViewModel : ViewModelBase
    {
        [ObservableProperty]
        private ObservableCollection<MeasureDotInfo> results = new();
    }
}
