using JZNB.AOI.Controls.ViewModels.Map.HeatMapAndDotMap;
using JZNB.AOI.Controls.ViewModels.Warpage;
using JZNB.AOI.NavContainer;
using Microsoft.Extensions.DependencyInjection;
using System.Windows.Controls;

namespace JZNB.AOI.Controls.Views.Warpage
{
    /// <summary>
    /// WarpageUC.xaml 的交互逻辑
    /// </summary>
    public partial class WarpageUC : UserControl
    {
        public WarpageUC()
        {
            InitializeComponent();
            if (System.ComponentModel.DesignerProperties.GetIsInDesignMode(this))
                return;
            DataContext = NavService.Services!.GetRequiredService<WarpageViewModel>();
            DotMapUC.DataContext = NavService.Services!.GetRequiredKeyedService<DotMapViewModel>("Warpage");
        }
    }
}
