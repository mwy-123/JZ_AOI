using CommunityToolkit.Mvvm.ComponentModel;
using HalconDotNet;
using JZ.AOI.Common;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Recipe;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using System.IO;
using System.Windows;
using System.Xml.Serialization;


namespace JZNB.AOI.Model.RecipeModel
{
    [Serializable]
    public partial class HeightMeasureInfo : RecipeModuleBase
    {
        public List<HeightMeasureOffsetInfo> HeightMeasureOffsetInfos { get; set; } = new List<HeightMeasureOffsetInfo>();

        public HeightMeasureInfo()
        {
            Name = "HeightMeasureInfo";
            DisplayName = "Height Measure Info";
        }
        public HeightMeasureOffsetInfo GetHeightMeasureOffsetInfo(string cameraKey,string lensKey)
        {
            HeightMeasureOffsetInfo heightMeasureOffsetInfo =null;
            heightMeasureOffsetInfo = HeightMeasureOffsetInfos.FirstOrDefault(x => x.CameraKey == cameraKey && x.LensKey == lensKey);
            return heightMeasureOffsetInfo;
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
