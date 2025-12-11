using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Map
{
    public partial class MapDie : ObservableObject
    {
        [ObservableProperty]
        private int index;

        [ObservableProperty]
        private double posX;

        [ObservableProperty]
        private double posY;

        [ObservableProperty]
        private double row;

        [ObservableProperty]
        private double column;

        [ObservableProperty]
        private double height;

        [ObservableProperty]
        private double width;


        [ObservableProperty]
        private bool isGood = true;

        [ObservableProperty]
        private double dieShift;

        [ObservableProperty]
        private double sOH;

        [ObservableProperty]
        private double crack;

        [ObservableProperty]
        private string toolTip = "";

    }

}
