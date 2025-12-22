using Cognex.VisionPro;
using Cognex.VisionPro.PMAlign;
using JZNB.AOI.Common;
using JZNB.AOI.Model;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Xml.Serialization;

namespace JZNB.AOI.Recipe.Model.RecipeModel
{
    public class WaferOffsetAlignmentByMark: RecipeModuleBase
    {
        // 识别到mark点的偏移范围 um
        private double _offsetRange;
        public double OffsetRange
        {
            get { return _offsetRange; }
            set { SetProperty(ref _offsetRange, value); }
        }

        public MarkPosition _offsetMark;
        public MarkPosition OffsetMark
        {
            get { return _offsetMark; }
            set { SetProperty(ref _offsetMark, value); }
        }


        public List<MarkPosition> _check = new List<MarkPosition>();
        public List<MarkPosition> CheckMarks
        {
            get { return _check; }
            set { SetProperty(ref _check, value); }
        }

        public WaferOffsetAlignmentByMark()
        {
            Name = "WaferOffsetAlignmentByMark";
            DisplayName = "Wafer Offset Alignment By Mark";
            InitMarks();
        }

        public override void InitMarks()
        {
            _offsetMark = new MarkPosition() { Name = "OffsetMark" };
        }

        public override void SaveMarkTempelates(string documentPath)
        {
            string subDir = "WaferOffsetAlignmentByMark";
            _offsetMark.Name = "OffsetMark";
            _offsetMark.TemplatePath = Path.Combine(documentPath, subDir, _offsetMark.Name + ".bmp");
            _offsetMark.SaveTemplate();
            foreach (var item in _check)
            {
                item.Name = item.Name + "_" + item.Index;
                item.TemplatePath = Path.Combine(documentPath, subDir, item.Name + ".bmp");
                item.SaveTemplate();
            }
        }

        public override void LoadMarkTempelates(string documentPath)
        {
            string subDir = "WaferOffsetAlignmentByMark";
            _offsetMark.LoadTemplate();
            foreach (var item in _check)
            {
                item.LoadTemplate();
            }
        }
    }

}
