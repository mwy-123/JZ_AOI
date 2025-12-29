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

        [ObservableProperty]
        private bool isMarkDie = false;

        [ObservableProperty]
        private bool isSampleDie = false;

        [ObservableProperty]
        private bool isTrainDie = false;

        [ObservableProperty]
        private bool isDisabledDie = true;

        [ObservableProperty]
        private BinCode mapBinCode = BinCodes.NoDie;

        [ObservableProperty]
        public char mapBadBinChar;

        [ObservableProperty]
        private BinCode jZMapBinCode = BinCodes.NoDie;

        [ObservableProperty]
        private string discription="";

        [ObservableProperty]
        private double idealX;

        [ObservableProperty]
        private double idealY;

        [ObservableProperty]
        private double actualX;

        [ObservableProperty]
        private double actualY;

        [ObservableProperty]
        private double deviation;

        public MapDie()
        {
            
        }

        public MapDie(int row, int col, double idealX, double idealY,
                          double actualX, double actualY)
        {
            Row = row;
            Column = col;
            Discription = $"({row},{col})";
            IdealX = idealX;
            IdealY = idealY;
            ActualX = actualX;
            ActualY = actualY;
            CalculateDeviation();
        }

        private void CalculateDeviation()
        {
            Deviation = Math.Sqrt(Math.Pow(ActualX - IdealX, 2) + Math.Pow(ActualY - IdealY, 2));
        }


    }

}
