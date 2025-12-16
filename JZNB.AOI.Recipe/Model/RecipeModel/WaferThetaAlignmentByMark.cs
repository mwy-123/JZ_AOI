using JZ.AOI.Common;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Recipe.Model
{
    public class WaferThetaAlignmentByMark : RecipeModuleBase
    {
        private MarkPosition _leftMark;
        public MarkPosition LeftMark
        {
            get
            {
                return _leftMark;
            }
            set
            {
                SetProperty(ref _leftMark, value);
                Marks["LeftMark"] = value;
            }
        }
        private MarkPosition _rightMark;
        public MarkPosition RightMark
        {
            get
            {
                return _rightMark;
            }
            set
            {
                SetProperty(ref _rightMark, value);
                Marks["RightMark"] = value;
            }
        }
        public WaferThetaAlignmentByMark()
        {
            Name = "WaferThetaAlignmentByMark";
            DisplayName = "Wafer theta alignment by mark";
            InitMarks();
            LeftMark = GetMarkByKey("LeftMark");
            RightMark = GetMarkByKey("RightMark");
        }

        public override void InitMarks()
        {
            AddMark("LeftMark",new MarkPosition());
            AddMark("RightMark",new MarkPosition());

        }
    }
}
