using JZNB.AOI.Common;
using JZNB.AOI.Model;
using JZNB.AOI.Recipe.Model;
using System;
using System.Collections.Generic;
using JZNB.AOI.Controls;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using JZNB.AOI.Controls.Views;

namespace JZNB.AOI.Recipe.ViewModel
{
    internal class WaferThetaAlignmentEditViewModel : ViewModelBase, IRecipeEditViewModel
    {
        private WaferThetaAlignment _waferThetaAlignment;

        private MeasureRecipe _currentRecipe;

        public event Action<MeasureRecipe> SaveRecipeDataEvent;

        public UserControl VisionView { get; set; }

        public WaferThetaAlignmentEditViewModel()
        {
            Title = "Theta Alignment";
           // VisionView = new VisionWindow();
        }

        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe)
        {
            _waferThetaAlignment = recipeModule as WaferThetaAlignment;
            if (_waferThetaAlignment == null || recipe == null)
                return;

            if (recipe.WaferThetaAlignment == _waferThetaAlignment)
            {
                _currentRecipe = recipe;
            }
            else
            {
                LogService.Error("WaferThetaAlignmentEditViewModel LoadRecipeData Error: wafer info dose not match recipe");
                return;
            }
           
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
            SaveRecipeData();
        }
    }
}
