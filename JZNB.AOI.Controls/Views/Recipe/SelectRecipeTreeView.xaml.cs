using JZNB.AOI.NavContainer;
using System.Windows.Controls;
using JZNB.AOI.Controls.ViewModels.Recipe;


using Microsoft.Extensions.DependencyInjection;

namespace JZNB.AOI.Controls.Views.Recipe
{
    /// <summary>
    /// SelectRecipeTreeView.xaml 的交互逻辑
    /// </summary>
    public partial class SelectRecipeTreeView : UserControl
    {
        public SelectRecipeTreeView()
        {
            InitializeComponent();
            var vm = NavService.Services!.GetRequiredService<SelectRecipeTreeViewModel>();
            this.DataContext = vm;
        }
    }
}
