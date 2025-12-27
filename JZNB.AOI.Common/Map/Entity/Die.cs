using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common.Map.Entity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Common.Map
{
    public partial class Die:ObservableObject
    {
        [ObservableProperty]
        private uint binXIndex;

        [ObservableProperty]
        private uint binYIndex;

        [ObservableProperty]
        private bool isMarkDie = false;

        [ObservableProperty]
        private bool isSampleDie = false;

        [ObservableProperty]
        private bool isTrainDie = false;

        [ObservableProperty]
        private bool isDisabledDie = true;

        [ObservableProperty]
        private BinCode mapBinCode =BinCodes.NoDie;

        [ObservableProperty]
        public char mapBadBinChar;

        [ObservableProperty]
        private BinCode jZMapBinCode = BinCodes.NoDie;
    }
}
