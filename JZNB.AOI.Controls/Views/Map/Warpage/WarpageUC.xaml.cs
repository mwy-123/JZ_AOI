using JZNB.AOI.Controls.ViewModels.HeatMap;
using JZNB.AOI.Controls.ViewModels.Map;
using JZNB.AOI.NavContainer;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using System.Windows.Controls;

namespace JZNB.AOI.Controls.Views.Map.Warpage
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
        }
       
    }
}
