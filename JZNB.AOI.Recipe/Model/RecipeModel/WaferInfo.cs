using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using JZ.AOI.Common;
using JZNB.AOI.Common;
using JZNB.AOI.Recipe.ViewModel;
using JZNB.AOI.Recipe.Views;

namespace JZNB.AOI.Recipe.Model
{
    [Serializable]
    public partial class WaferInfo : RecipeModuleBase
    {
        [ObservableProperty]
        private WaferSize _waferSize= WaferSize.Inch8;

        [ObservableProperty]
        private FiducialType _fiducialType = FiducialType.Notch;

        [ObservableProperty]
        private uint _cycleCount = 1;

        [ObservableProperty]
        private RectSize _dieSize = new RectSize();

        [ObservableProperty]
        private double _dieStep = 0;

        [ObservableProperty]
        private double _waferRowCount = 0;

        [ObservableProperty]
        private double _waferColCount = 0;

        public WaferInfo ()
        {
            Name = "WaferInfo";
            DisplayName = "Wafer Info";
            EditViewType = typeof(WaferInfoEditView);
            EditViewModelType = typeof(WaferInfoEditViewModel); 
        }
    }
}
