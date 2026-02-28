using CommunityToolkit.Mvvm.ComponentModel;
using HalconDotNet;
using JZNB.AOI.Algo;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Model.RecipeModel.Crack;
using JZNB.AOI.Model.RecipeModel.Crack.VMConfig;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.RecipeModel.Crack.VMConfig
{
    /// <summary>
    /// Crack 信息模型
    /// </summary>
    public partial class CrackInfo : RecipeModuleBase
    {
        #region 公共参数
        /// <summary>
        /// 使用的镜头
        /// </summary>
        public Magnification SelectedMagnification { get; set; } = Magnification.Lens_10X;

        /// <summary>
        /// 使用的相机
        /// </summary>
        public CameraType SelectedCameraType { get; set; } = CameraType.WhiteLightCamera;



        private ObservableCollection<UnitInfo> selectUnitLists = new ObservableCollection<UnitInfo>();

        /// <summary>
        /// 当前选中Unit的集合
        /// </summary>
        public ObservableCollection<UnitInfo> SelectUnitLists
        {
            get { return selectUnitLists; }
            set { selectUnitLists = value;  OnPropertyChanged(); }
        }


        private UnitInfo selectUnit;
        /// <summary>
        /// 当前选中的单颗Unit
        /// </summary>
        public UnitInfo SelectUnit
        {
            get { return selectUnit; }
            set { selectUnit = value; OnPropertyChanged(); }
        }


        #endregion

        #region 各个VM子模块的参数
        [ObservableProperty]
        public SelectCreateGoldenDieConfig selectCreateGoldenDieConfig = new();

        [ObservableProperty]
        public CrackCreateGoldenConfig crackCreateGoldenConfig = new();

        [ObservableProperty]
        public TrainGoldenConfig trainGoldenConfig = new();

        [ObservableProperty]
        public SetRegionInterestConfig setRegionInterestConfig = new();

        /// <summary>
        /// 是否使用算法拼接
        /// false: 使用硬拼接（小Die或选择了硬拼接）
        /// true: 使用算法库拼接（大Die且选择了算法拼接）
        /// </summary>
        public bool useAlgStitch = false;
        #endregion

        public CrackInfo()
        {
            Name = "Crack";
            DisplayName = "Crack";
        }



        public override bool Cancel()
        {
            return true;
        }

        public override bool Run(MeasureRecipe recipe)
        {
            return true;
        }
    }
}
