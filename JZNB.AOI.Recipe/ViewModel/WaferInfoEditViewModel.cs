using CommunityToolkit.Mvvm.ComponentModel;
using JZ.AOI.Common;
using JZNB.AOI.Common;
using JZNB.AOI.Recipe.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace JZNB.AOI.Recipe.ViewModel
{
    public partial class WaferInfoEditViewModel:ViewModelBase,IRecipeEditViewModel
    {
        private string recipeFilePath = string.Empty;

        private WaferInfo waferInfo;

        [ObservableProperty]
        private WaferSize _waferSize = WaferSize.Inch8;

        [ObservableProperty]
        private FiducialType _fiducialType;

        [ObservableProperty]
        private uint _cycleCount;

        [ObservableProperty]
        private RectSize _dieSize;

        [ObservableProperty]
        private double _dieStep;

        [ObservableProperty]
        private double _waferRowCount = 0;

        [ObservableProperty]
        private double _waferColCount = 0;


        public WaferInfoEditViewModel()
        {
            Title = "Wafer Info Edit ViewModel";
       
            Init();
        }
        private void Init()
        {
      
        }



        public void LoadRecipeData(RecipeModuleBase recipeModule)
        {
            waferInfo = recipeModule as WaferInfo;
            if (waferInfo == null)
                return;
            WaferSize = waferInfo.WaferSize;
            FiducialType = waferInfo.FiducialType;
            CycleCount = waferInfo.CycleCount;
            DieSize = waferInfo.DieSize;
            DieStep = waferInfo.DieStep;
            WaferRowCount = waferInfo.WaferRowCount;
            WaferColCount = waferInfo.WaferColCount;
        }

        public bool SaveRecipeData()
        {
            return true;
        }

        public bool RunTeach()
        {
            return true;
        }

        public void UnLoadedView(object sender, RoutedEventArgs e)
        {
            //当页面被卸载时保存recipe数据
        }
    }
}
