using CommunityToolkit.Mvvm.ComponentModel;
using JZ.AOI.Common;
using JZNB.AOI.Common;
using JZNB.AOI.Recipe.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Recipe.ViewModel
{
    public partial class WaferInfoEditViewModel:ViewModelBase
    {
        private string recipeFilePath = string.Empty;

        private WaferInfoModel waferInfoModel;

        [ObservableProperty]
        private WaferSize _waferSize = WaferSize._8Inch;

        public WaferInfoEditViewModel(string recipeFilePath, WaferInfoModel waferInfoModel)
        {
            Title = "Wafer Info Edit ViewModel";
            this.recipeFilePath = recipeFilePath;
            this.waferInfoModel = waferInfoModel;
            Init();
        }
        private void Init()
        {

        }
    }
}
