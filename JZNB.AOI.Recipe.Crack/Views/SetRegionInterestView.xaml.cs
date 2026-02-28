using JZNB.AOI.Model.RecipeModel.Crack;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe.Crack.ViewModel;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using System.Windows.Controls;


namespace JZNB.AOI.Recipe.Crack.Views
{
    /// <summary>
    /// SetRegionInterestView.xaml 的交互逻辑
    /// </summary>
    public partial class SetRegionInterestView : UserControl
    {

        public SetRegionInterestView()
        {
            InitializeComponent();
            var viewmodel = NavService.Services?.GetRequiredService<CrackEditViewModel>();
            if (viewmodel != null)
            {
                viewmodel.EnableMultiSelect = false;
            }
        }
    }
}
