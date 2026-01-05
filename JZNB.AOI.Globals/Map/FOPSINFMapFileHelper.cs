using JZNB.AOI.Logging;
using JZNB.AOI.Model.Map;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Xml.Serialization;

namespace JZNB.AOI.Globals.Map
{
    public class FOPSINFMapFileHelper : BaseMapFileHelper
    {
        private string goodDieCode = "00";
        private string noDieCode = "__";
        private string uninspectedDieCode = "@@";
        public override void SetBinCodes()
        {
            base.SetBinCodes();

            BinCodes.SetBinCode(eBinCodeDie.GoodDie, new BinCode()
            {
                Code = goodDieCode,
                DieType = BinCodes.GoodDie.DieType,
                ColorBrush = BinCodes.GoodDie.ColorBrush,
            });

            BinCodes.SetBinCode(eBinCodeDie.NoDie, new BinCode()
            {
                Code = noDieCode,
                DieType = BinCodes.NoDie.DieType,
                ColorBrush = BinCodes.NoDie.ColorBrush,
            });

            BinCodes.SetBinCode(eBinCodeDie.UninspectedDie, new BinCode()
            {
                Code = uninspectedDieCode,
                DieType = BinCodes.UninspectedDie.DieType,
                ColorBrush = BinCodes.UninspectedDie.ColorBrush,
            });

        }
    }
}
