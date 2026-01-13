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

namespace JZNB.AOI.Model.RecipeModel
{
    public class WaferThetaAlignmentByMark : RecipeModuleBase
    {
        private MarkPosition _leftMark = new MarkPosition();
        public MarkPosition LeftMark
        {
            get
            {
                return _leftMark;
            }
            set
            {
                SetProperty(ref _leftMark, value);
            }
        }
        private MarkPosition _rightMark = new MarkPosition();
        public MarkPosition RightMark
        {
            get
            {
                return _rightMark;
            }
            set
            {
                SetProperty(ref _rightMark, value);
              
            }
        }
        public WaferThetaAlignmentByMark()
        {
            Name = "WaferThetaAlignmentByMark";
            DisplayName = "Wafer theta alignment by mark";
            InitMarks();
        }

        public  void InitMarks()
        {
            LeftMark = new MarkPosition() { Name = "LeftMark" };
            RightMark = new MarkPosition() { Name = "RightMark" };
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
