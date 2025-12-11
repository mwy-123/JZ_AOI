using CommunityToolkit.Mvvm.ComponentModel;
using JZ.AOI.Common;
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

        private Position3D _startPosition;
        public Position3D StartPosition
        {
            get => _startPosition;
            set => SetProperty(ref _startPosition, value);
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

        public WaferMapInfo()
        {
            Name = "WaferMapInfo";
            DisplayName = "Wafer Map Info";
        }
    }
}
