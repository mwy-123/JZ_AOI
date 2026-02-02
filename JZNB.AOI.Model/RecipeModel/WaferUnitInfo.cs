using CommunityToolkit.Mvvm.ComponentModel;
using HalconDotNet;
using JZ.AOI.Common;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Recipe;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using System.IO;
using System.Windows;
using System.Xml.Serialization;


namespace JZNB.AOI.Model.RecipeModel
{
    [Serializable]
    public partial class WaferUnitInfo : RecipeModuleBase
    {
        public int DieNumber { get; set; } = 1;

        //重复像素
        private int _overlaPixel;
        public int OverlaPixel
        {
            get => _overlaPixel;
            set => SetProperty(ref _overlaPixel, value);
        }

        private int _jumpDistance;
        public int JumpDistance
        {
            get => _jumpDistance;
            set => SetProperty(ref _jumpDistance, value);
        }

        private bool _isFlyGrab;
        public bool IsFlyGrab
        {
            get => _isFlyGrab;
            set => SetProperty(ref _isFlyGrab, value);
        }

        private double _tilUnitImageScale;
        public double TilUnitImageScale
        {
            get => _tilUnitImageScale;
            set => SetProperty(ref _tilUnitImageScale, value);
        }

        public double GrabUnitZPosition { get; set; }

        //拍全图的模板Unit的行列号
        public RowColumn TemplateUnitRowColumn { get; set;}

        public string RecipeMoudelDirectory { get; set; } = "WaferUnitInfo";
        public string UnitImageSaveName { get; set; } = "UnitImage.bmp";
        public string UnitMatSaveName { get; set; } = "UnitMat.tup";
        public string UnitMatFullPath { get; set; }
        public string UnitImageFullPath { get; set; }
        public string UnitImageCameraKey { get; set; } 
        public string UnitImageLensKey { get; set; }

        public WaferUnitInfo()
        {
            Name = "WaferUnitInfo";
            DisplayName = "Wafer Unit Info";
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
