using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.Camera;
using JZNB.AOI.Logging;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Model.RecipeModel.Crack;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using JZNB.AOI.Service.VisionService;
using JZNB.AOI.ViewTool.RecipeTool;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace JZNB.AOI.Recipe.Crack.ViewModel
{
    public partial class CrackEditViewModel : RecipeEditViewModelBase, IRecipeEditViewModel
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

        #region Crack 拼Die Map图参数



        /// <summary>
        /// 是否启用模板训练优化
        /// </summary>
        [ObservableProperty]
        private bool optimizeGddTrain;

        #endregion


        #region 构造函数
        public CrackEditViewModel()
        {  
            foreach (var filterType in Enum.GetValues(typeof(SelectDieCorner)).Cast<SelectDieCorner>())
            {
               SelectDieCorners.Add(filterType);
            }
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
            return true;
        }

        public void UnLoadedView(object sender, RoutedEventArgs e)
        {
        }
        #endregion


        #region 命令

        #endregion


        #region 方法
        /// <summary>
        /// 获取当前Die的CrackData
        /// 包含制作的模板
        /// </summary>
        private DieCrackData GetCurrentDieCrackData(int  dieIndex)
        {
            if (DieInfoList != null && dieIndex >= 0 && dieIndex < DieInfoList.Count)
            {
                return DieInfoList[dieIndex].CrackSelectDieData;
            }
            return null;
        }
        #endregion
    }
}
