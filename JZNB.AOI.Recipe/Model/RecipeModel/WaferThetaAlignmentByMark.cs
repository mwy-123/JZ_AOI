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

        /// <summary>
        /// 左Mark点
        /// </summary>
        public MarkPosition LeftMark
        {
            get { return _leftMark; }
            set { SetProperty(ref _leftMark, value); }
        }
        private MarkPosition _leftMark = new MarkPosition();


        /// <summary>
        /// 右Mark点
        /// </summary>
        public MarkPosition RightMark
        {
            get { return _rightMark; }
            set { SetProperty(ref _rightMark, value); }
        }
        private MarkPosition _rightMark = new MarkPosition();



        public WaferThetaAlignmentByMark()
        {
            Name = "WaferThetaAlignmentByMark";
            DisplayName = "Wafer theta alignment by mark";
        }
    }
}
