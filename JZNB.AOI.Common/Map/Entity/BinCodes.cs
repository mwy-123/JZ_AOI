using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Xml.Serialization;

namespace JZNB.AOI.Common.Map.Entity
{
    public enum eBinCodeDie
    {
        GoodDie,
        BadDie,
        NgDie,
        NoDie,
        UninspectedDie,
        Edgedie,
        ReferenceDie,
        SampleDie,
        MetrologyDie,
        GoldenDie,
        InspectionDie,
        SampleFocusDie,
        TrainDie,

    }

    public class BinCodes
    {
        public static  BinCode GoodDie = new BinCode(0, "01", Brushes.DarkGray);

        public static  BinCode BadDie = new BinCode(1, "0B", Brushes.DarkRed);

        public static  BinCode NgDie = new BinCode(12, "TT", Brushes.Pink);

        public static  BinCode NoDie = new BinCode(2, "__", Brushes.White);

        public static  BinCode UninspectedDie = new BinCode(3, "@@", Brushes.Gray);

        public static  BinCode EdgeDie = new BinCode(4, "FD", Brushes.Yellow);

        public static  BinCode ReferenceDie = new BinCode(5, "FF", Brushes.DimGray);

        public static  BinCode SampleDie = new BinCode(6, "SD", Brushes.Orange);

        public static  BinCode MetrologyDie = new BinCode(7, "MD", Brushes.Gold);

        public static  BinCode GoldenDie = new BinCode(8, "GD", Brushes.Cyan);

        public static  BinCode InspectionDie = new BinCode(9, "ID", Brushes.Red);

        public static  BinCode SampleFocusDie = new BinCode(10, "SF", Brushes.OrangeRed);

        public static  BinCode TrainDie = new BinCode(11, "TD", Brushes.Blue);

        public static void SetBinCode(eBinCodeDie die, BinCode binCode)
        {
            switch (die)
            {
                case eBinCodeDie.GoodDie:
                    GoodDie = binCode;
                    break;
                case eBinCodeDie.NgDie:
                    NgDie = binCode;
                    break;
                case eBinCodeDie.TrainDie:
                    TrainDie = binCode;
                    break;
                case eBinCodeDie.BadDie:
                    BadDie = binCode;
                    break;
                case eBinCodeDie.GoldenDie:
                    GoldenDie = binCode;
                    break;
                case eBinCodeDie.Edgedie:
                    EdgeDie = binCode;
                    break;
                case eBinCodeDie.InspectionDie:
                    InspectionDie = binCode;
                    break;
                case eBinCodeDie.ReferenceDie:
                    ReferenceDie = binCode;
                    break;
                case eBinCodeDie.MetrologyDie:
                    MetrologyDie = binCode;
                    break;
                case eBinCodeDie.SampleDie:
                    SampleDie = binCode;
                    break;
                case eBinCodeDie.UninspectedDie:
                    UninspectedDie = binCode;
                    break;
                case eBinCodeDie.NoDie:
                    NoDie = binCode;
                    break;
              
            }
        }

    }

}
