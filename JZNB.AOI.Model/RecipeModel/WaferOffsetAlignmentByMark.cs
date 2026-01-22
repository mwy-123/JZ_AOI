using JZNB.AOI.Common;
using JZNB.AOI.Model.Recipe;
using System.Xml.Serialization;

namespace JZNB.AOI.Model.RecipeModel
{
    public class WaferOffsetAlignmentByMark: RecipeModuleBase
    {
        // 识别到mark点的偏移范围 um
        private Position2D _offsetRange;
        public Position2D OffsetRange
        {
            get { return _offsetRange; }
            set { SetProperty(ref _offsetRange, value); }
        }

        // 是否检查偏移
        private bool isCheckOffset;
        public bool IsCheckOffset
        {
            get { return isCheckOffset; }
            set { SetProperty(ref isCheckOffset, value); }
        }

        public Position2D NowWaferOffset { get; set; } = new Position2D();

        private List<OffsetMarkPosition> offsetMarks = new List<OffsetMarkPosition>();
        public List<OffsetMarkPosition> OffsetMarks
        {
            get { return offsetMarks; }
            set { SetProperty(ref offsetMarks, value); }
        }

        public WaferOffsetAlignmentByMark()
        {
            Name = "WaferOffsetAlignmentByMark";
            DisplayName = "Wafer Offset Alignment By Mark";
        }

        //标记的识别位置，重置将导致原标记丢失
        public Position2D MarkStagePos {  get; set;} = null;

        public override bool Run(MeasureRecipe recipe)
        {
            return true;
        }

        public void MarkInit()
        {
            OffsetMarkPosition offsetMark = new OffsetMarkPosition("OffsetMark", false);
            offsetMarks.Add(offsetMark);
        }

        public override bool Cancel()
        {
            return true;
        }
    }

}
