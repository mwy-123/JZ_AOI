using CommunityToolkit.Mvvm.ComponentModel;
using HalconDotNet;
using JZ.AOI.Common;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Recipe;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using SQLitePCL;
using System.IO;
using System.Windows;
using System.Xml.Serialization;


namespace JZNB.AOI.Model.RecipeModel
{
    [Serializable]
    public partial class WaferMapInfo : RecipeModuleBase
    {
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

        //所有Unit的集合
        private List<List<UnitInfo>> unitInfos = new List<List<UnitInfo>>();
        public List<List<UnitInfo>> UnitInfos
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
        private ShapeModelFindArg shapeModelFindArg = new ShapeModelFindArg();
        public ShapeModelFindArg ShapeModelFindArg
        {
            get => shapeModelFindArg;
            set => SetProperty(ref shapeModelFindArg, value);
        }

        private NCCModelFindArg nccModelFindArg = new NCCModelFindArg();
        public NCCModelFindArg NccModelFindArg
        {
            get => nccModelFindArg;
            set => SetProperty(ref nccModelFindArg, value);
        }

        //获取waferMap绘制信息 radius = wafer半径 mm
        public DrawWaferMapInfo GetDrawWaferInfo(double radius = 150)
        {
            DrawWaferMapInfo info = new DrawWaferMapInfo();
            if (UnitInfos.Count == 0)
            {
                info.WaferRadius = radius;
                info.RowCount = 0;
                info.ColumnCount = 0;
                info.UnitStep = new Position2D();
                info.DrawNotchInfo = new DrawNotchInfo();
                return info;
            }
            info.RowCount = MapRow;
            info.ColumnCount = MapColumn;
            info.WaferRadius = radius;
            info.UnitStep.X = UnitStep.X;
            info.UnitStep.Y = UnitStep.Y;
            info.AllUnits = UnitInfos;
            info.DrawNotchInfo = new DrawNotchInfo();
            return info;
        }

        public string RecipeMoudelDirectory { get; set; } = "WaferMapInfo";
        public string UnitTemplateSaveName { get; set; } = "UnitTemplate";

        public string WaferImageSaveName { get; set; } = "WaferImage.bmp";
        public string WaferMatSaveName { get; set; } = "WaferMat.tup";
        public string WaferMatFullPath { get; set; }
        public string WaferImageFullPath { get; set; }

        public string WaferMapCameraKey { get; set; } = "";
        
        public string WaferMapLensKey { get; set; } = "";

        public double PositionZ { get; set; }

        public UnitInfo GetUnitByRowCol(int row, int col)
        {
            UnitInfo res = null; 
            for (int i = 0; i < UnitInfos.Count; i++)
            {
                for(int j = 0; j < UnitInfos[i].Count; j++)
                {
                    if(UnitInfos[i][j].Row == row && UnitInfos[i][j].Column == col)
                    {
                        res =  UnitInfos[i][j];
                    }
                }

            }

            return res;

        }
        public UnitInfo GetUnitByRowCol(RowColumn rc)
        {
            UnitInfo res = null;
            for (int i = 0; i < UnitInfos.Count; i++)
            {
                for (int j = 0; j < UnitInfos[i].Count; j++)
                {
                    if (UnitInfos[i][j].Row == rc.Row && UnitInfos[i][j].Column == rc.Column)
                    {
                        res = UnitInfos[i][j];
                    }
                }

            }

            return res;
        }
        public List<UnitInfo> GetActiveUnits()
        {
            return UnitInfos.SelectMany(x => x).Where(x => x.IsActive).ToList();
        }
        public static UnitInfo GetUnitByRowCol(WaferMapInfo map, RowColumn rc)
        {
            UnitInfo res = null;
            var UnitInfos = map.UnitInfos;
            for (int i = 0; i < UnitInfos.Count; i++)
            {
                for (int j = 0; j < UnitInfos[i].Count; j++)
                {
                    if (UnitInfos[i][j].Row == rc.Row && UnitInfos[i][j].Column == rc.Column)
                    {
                        res = UnitInfos[i][j];
                    }
                }
            }
            return res;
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
