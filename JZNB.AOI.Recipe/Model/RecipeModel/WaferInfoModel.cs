using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using JZ.AOI.Common;
using JZNB.AOI.Common;

namespace JZNB.AOI.Recipe.Model
{
    [Serializable]
    public partial class WaferInfoModel : RecipeModuleBase
    {
        [ObservableProperty]
        private WaferSize _waferSize= WaferSize._8Inch;

        [ObservableProperty]
        private FiducialType _fiducialType = FiducialType.Notch;

        [ObservableProperty]
        private Size _dieSize = new Size();

        [ObservableProperty]
        private double _dieStep = 0;

        [ObservableProperty]
        private double _waferRowCount = 0;

        [ObservableProperty]
        private double _waferColCount = 0;
    }
}
