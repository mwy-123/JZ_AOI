using JZ.AOI.Common;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Model;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Documents;
using System.Xml.Serialization;

namespace JZNB.AOI.Model.RecipeModel
{
    public class WaferThetaAlignmentByMark : RecipeModuleBase
    {
        private MarkPosition firstMark = new MarkPosition("FirstMark");
        public MarkPosition FirstMark
        {
            get
            {
                return firstMark;
            }
            set
            {
                SetProperty(ref firstMark, value);
            }
        }
        private MarkPosition secondMark = new MarkPosition("SecondMark");
        public MarkPosition SecondMark
        {
            get
            {
                return secondMark;
            }
            set
            {
                SetProperty(ref secondMark, value);
              
            }
        }

        private bool isCheckAngle = true;
        public bool IsCheckAngle
        {
            get => isCheckAngle;
            set
            {
                SetProperty(ref isCheckAngle, value);
            }
        }
        public WaferThetaAlignmentByMark()
        {
            Name = "WaferThetaAlignmentByMark";
            DisplayName = "Wafer theta alignment by mark";
 
        }

        public override bool Run(MeasureRecipe recipe)
        {
            return true;
        }

        public override bool Cancel()
        {
            return true;
        }
    }
}
