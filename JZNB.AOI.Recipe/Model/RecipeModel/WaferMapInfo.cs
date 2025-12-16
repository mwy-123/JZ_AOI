using CommunityToolkit.Mvvm.ComponentModel;
using JZ.AOI.Common;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Model;


namespace JZNB.AOI.Recipe.Model
{
    [Serializable]
    public partial class WaferMapInfo : RecipeModuleBase
    {
        private RowColumn _waferMapRowColumnInfo;
        public RowColumn WaferMapRowColumnInfo
        {
            get => _waferMapRowColumnInfo;
            set => SetProperty(ref _waferMapRowColumnInfo, value);
        }
        private int _mapRow;
        public int MapRow
        {
            get => _mapRow;
            set => SetProperty(ref _mapRow, value);
        }

        private int _mapColumn;
        public int MapColumn
        {
            get => _mapColumn;
            set => SetProperty(ref _mapColumn, value);
        }

        private Position3D _startPosition;
        public Position3D StartPosition
        {
            get => _startPosition;
            set => SetProperty(ref _startPosition, value);
        }

        private string _unitImagePath;
        public string UnitImagePath
        {
            get => _unitImagePath;
            set => SetProperty(ref _unitImagePath, value);
        }

        //重复像素
        private int _overlaPixel;
        public int OverlaPixel
        {
            get => _overlaPixel;
            set => SetProperty(ref _overlaPixel, value);
        }

        private Position2D _unitSize;
        public Position2D UnitSize
        {
            get => _unitSize;
            set => SetProperty(ref _unitSize, value);
        }

        private List<UnitInfo> unitInfos = new List<UnitInfo>();
        public List<UnitInfo> UnitInfos
        {
            get => unitInfos;
            set => SetProperty(ref unitInfos, value);
        }

        public string TemplateSavePath { get; set; }
        public WaferMapInfo()
        {
            Name = "WaferMapInfo";
            DisplayName = "Wafer Map Info";
            InitMarks();
        }

        public override void InitMarks()
        {
            MarkPosition OffsetMark = new MarkPosition();
            Marks.Add("TemplateMark", OffsetMark);
        }
    }
}
