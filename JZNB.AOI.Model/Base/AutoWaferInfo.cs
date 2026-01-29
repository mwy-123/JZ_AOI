using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using JZNB.AOI.Model.RecipeModel;

namespace JZNB.AOI.Model
{
    public partial class AutoWaferInfo:ObservableObject
    {
        [ObservableProperty]
        private eWaferType waferType;

        [ObservableProperty]
        private WaferSize waferSize;

        [ObservableProperty]
        private string waferID="";

        [ObservableProperty]
        private string laserMark="";

        [ObservableProperty]
        private eLoadPort inLoadPort;

        [ObservableProperty]
        private eLoadPort outLoadPort;

        [ObservableProperty]
        private bool isLoaded;

        [ObservableProperty]
        private bool isUnloaded;

        [ObservableProperty]
        private bool isAligned;

        [ObservableProperty]
        private bool isFliped;

        [ObservableProperty]
        private bool isMeasured;

        [ObservableProperty]
        private string inSlot="";

        [ObservableProperty]
        private string outSlot="";

        [ObservableProperty]
        private int cycleNumber;


        [ObservableProperty]
        private MeasureRecipe? recipe;
    }
}
