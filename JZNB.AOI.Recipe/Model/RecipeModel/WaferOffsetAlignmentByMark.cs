using Cognex.VisionPro;
using Cognex.VisionPro.PMAlign;
using JZNB.AOI.Common;
using JZNB.AOI.Model;
using SqlSugar;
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
        public Position2D LastOffset { get; set;} = new Position2D();
        public MarkPosition _offsetMark =new MarkPosition();
        public MarkPosition OffsetMark
        {
            get { return _offsetMark; }
            set { SetProperty(ref _offsetMark, value); }
        }
        public string OffsetMarkSaveName { get; set;} = "OffsetMark.shm";
        public Position2D NowWaferOffset = new Position2D();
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
        }
        public Position2D MarkStagePos {  get; set;} = new Position2D();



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
