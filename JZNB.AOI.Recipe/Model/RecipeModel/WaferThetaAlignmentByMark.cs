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
              
            }
        }
        public WaferThetaAlignmentByMark()
        {
            Name = "WaferThetaAlignmentByMark";
            DisplayName = "Wafer theta alignment by mark";
            InitMarks();
        }

        public override void InitMarks()
        {
            LeftMark = new MarkPosition() { Name = "LeftMark" };
            RightMark = new MarkPosition() { Name = "RightMark" };
        }

        public override void SaveMarkTempelates(string documentPath)
        {
            string subDir = "WaferThetaAlignmentByMark";

            string filePathLeft = Path.Combine(documentPath, subDir, LeftMark.Name, ".bmp");
            string filePathRight = Path.Combine(documentPath, subDir, RightMark.Name, ".bmp");
            LeftMark.TemplatePath = filePathLeft;
            RightMark.TemplatePath = filePathRight;
            LeftMark.SaveTemplate();
            RightMark.SaveTemplate();
        }

        public override void LoadMarkTempelates(string documentPath)
        {
            string subDir = "WaferThetaAlignmentByMark";
            LeftMark.LoadTemplate();
            RightMark.LoadTemplate();
        }
    }
}
