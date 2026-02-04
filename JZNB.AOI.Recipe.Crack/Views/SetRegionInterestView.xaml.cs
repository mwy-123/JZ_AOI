using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe.Crack.ViewModel;
using Microsoft.Extensions.DependencyInjection;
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
            DataContext = NavService.Services?.GetRequiredService<CrackEditViewModel>();
        }
    }
}
