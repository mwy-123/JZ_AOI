using CommunityToolkit.Mvvm.ComponentModel;
using HalconDotNet;
using JZ.AOI.Common;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Model;
using SharpVectors.Dom.Svg;
using System.IO;
using System.Windows;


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

        //重复像素
        private int _overlaPixel;
        public int OverlaPixel
        {
            get => _overlaPixel;
            set => SetProperty(ref _overlaPixel, value);
        }

        private Position2D _unitSize = new Position2D();
        public Position2D UnitSize
        {
            get => _unitSize;
            set => SetProperty(ref _unitSize, value);
        }

        private Position2D _unitStep = new Position2D();
        public Position2D UnitStep
        {
            get => _unitStep;
            set => SetProperty(ref _unitStep, value);
        }

        private List<UnitInfo> unitInfos = new List<UnitInfo>();
        public List<UnitInfo> UnitInfos
        {
            get => unitInfos;
            set => SetProperty(ref unitInfos, value);
        }

        public string RecipeMoudelDirectory { get; set; } = "WaferMapInfo";
        public string UnitTemplateSaveName { get; set; } = "UnitTemplate";
        public string UnitMapSaveName { get; set; } = "UnitImage.bmp";
        public string UnitMatSaveName { get; set; } = "UnitMat.tup";

        public string WaferImageSaveName { get; set; } = "WaferImage.bmp";
        public string WaferMatSaveName { get; set; } = "WaferMat.tup";
        public string WaferMatFullPath { get; set; }
        public string WaferImageFullPath { get; set; }
        private string _unitImagePath;
        public string UnitImagePath
        {
            get => _unitImagePath;
            set => SetProperty(ref _unitImagePath, value);
        }

        public string CameraKey { get; set; }
        
        public string LensKey { get; set; }
        public static Position2D GetUnitSize()
        {
            var unitSize = new Position2D();
            //rb： 185.936  240.915
            //lt：180.311 235.482
            unitSize.X = 185.936 - 180.311;
            unitSize.Y = 240.915 - 235.482;
            return unitSize;
        }
        public static Position2D GetUnitStep()
        {
            var unitStep = new Position2D();
            //rb： 186.213  241.182
            //lt：180.311 235.482
            unitStep.X = 186.213 - 180.311;
            unitStep.Y = 241.182 - 235.482;
            return unitStep;
        }
        public WaferMapInfo()
        {
            Name = "WaferMapInfo";
            DisplayName = "Wafer Map Info";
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
