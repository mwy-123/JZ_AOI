using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using JZNB.AOI.Model.Recipe;
using JZNB.AOI.Model.RecipeModel;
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
        private ObservableCollection<WarpageMeasurePosition> results = new();
    }
}
