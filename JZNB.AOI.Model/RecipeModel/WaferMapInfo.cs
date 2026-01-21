using CommunityToolkit.Mvvm.ComponentModel;
using HalconDotNet;
using JZ.AOI.Common;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Model;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using System.IO;
using System.Windows;
using System.Xml.Serialization;


namespace JZNB.AOI.Model.RecipeModel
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
        private bool isUseShapeModel;
        public bool IsUseShapeModel
        {
            get => isUseShapeModel;
            set => SetProperty(ref isUseShapeModel, value);
        }
        private ShapeModelFindArg shapeModelFindArg;
        public ShapeModelFindArg ShapeModelFindArg
        {
            get => shapeModelFindArg;
            set => SetProperty(ref shapeModelFindArg, value);
        }

        private NCCModelFindArg nccModelFindArg;
        public NCCModelFindArg NccModelFindArg
        {
            get => nccModelFindArg;
            set => SetProperty(ref nccModelFindArg, value);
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

        public string WaferMapCameraKey { get; set; }
        
        public string WaferMapLensKey { get; set; }

        public string UnitMapCameraKey { get; set; } 

        public string UnitMapLensKey { get; set; }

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
