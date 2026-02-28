using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HalconDotNet;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Recipe.Crack.Interface;
using JZNB.AOI.Service.VisionService;
using JZNB.AOI.ViewTool.RecipeTool;
using System.Windows;
using JZNB.AOI.Model.RecipeModel.Crack.VMConfig;

namespace JZNB.AOI.Recipe.Crack.ViewModel
{
    public partial class CrackEditViewModel : RecipeEditViewModelBase, IRecipeEditViewModel,ICrackContext
    {
        #region Crack参数
        private CrackInfo crackInfo;

        public CrackInfo CrackInfo
        {
            get { return crackInfo; }
            set { crackInfo = value; OnPropertyChanged(); }
        }
        #endregion

        #region Wafer 操作数据
        private bool enableMultiSelect = true;
        /// <summary>
        /// 是否启用多选Die
        /// </summary>
        public bool EnableMultiSelect
        {
            get { return enableMultiSelect; }
            set { enableMultiSelect = value; OnPropertyChanged(); }
        }

        private bool showWaferBoundary = true;
        /// <summary>
        /// 是否显示晶圆边界
        /// </summary>
        public bool ShowWaferBoundary
        {
            get { return showWaferBoundary; }
            set { showWaferBoundary = value; OnPropertyChanged(); }
        }
        #endregion


        #region 子ViewModel
        [ObservableProperty]
        private SelectCreateGoldenDieViewModel selectCreateGoldenDieVM;

        [ObservableProperty]
        private CrackCreateGoldenViewModel crackCreateGoldenVM;

        [ObservableProperty]
        private SetRegionInterestViewModel setRegionInterestVM;

        [ObservableProperty]
        private TrainGoldenViewModel trainGoldenVM;
        #endregion

        #region 构造函数
        public CrackEditViewModel()
        {
            SelectCreateGoldenDieVM = new SelectCreateGoldenDieViewModel(this);
            CrackCreateGoldenVM = new CrackCreateGoldenViewModel(this);
            setRegionInterestVM = new SetRegionInterestViewModel(this);
            trainGoldenVM = new TrainGoldenViewModel(this);
        }
        #endregion

        #region IRecipeEditViewModel 接口
        public event Action<MeasureRecipe> SaveRecipeDataEvent;

        public bool CancelTeach()
        {
            return true;
        }

        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe)
        {
            CrackInfo = recipeModule as CrackInfo;
            if (CrackInfo == null || recipe == null)
                return;

            if (recipe.CrackInfo == this.CrackInfo)
            {
                _currentRecipe = recipe;
            }
            else
            {
                LogService.Error("CrackViewModel LoadRecipeData Error: wafer info dose not match recipe");
                return;
            }
            AxisX = MotionService?.AxisX;
            AxisY = MotionService?.AxisY;
            AxisZ = MotionService?.AxisZ;
            AxisR = MotionService?.AxisR;
        }

        public bool RunTeach()
        {
            return true;
        }

        public bool SaveRecipeData()
        {
            SelectCreateGoldenDieVM?.Save();
            return true;
        }

        public void UnLoadedView(object sender, RoutedEventArgs e)
        {
        }

        public void LoadedView(object sender, RoutedEventArgs e)
        {
           
        }
        #endregion


        #region 命令

        #endregion


        #region 方法

        #endregion
    }
}
