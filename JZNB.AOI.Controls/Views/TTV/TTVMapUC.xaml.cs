using JZNB.AOI.Controls.ViewModels.Map.HeatMapAndDotMap;
using JZNB.AOI.Controls.ViewModels.TTV;
using JZNB.AOI.NavContainer;
using Microsoft.Extensions.DependencyInjection;
using System.Windows.Controls;

namespace JZNB.AOI.Controls.Views.TTV
{
    /// <summary>
    /// TTVMapUC.xaml 的交互逻辑
    /// </summary>
    public partial class TTVMapUC : UserControl
    {
        public TTVMapUC()
        {
            InitializeComponent();
            if (System.ComponentModel.DesignerProperties.GetIsInDesignMode(this))
                return;
            DataContext = NavService.Services!.GetRequiredService<TTVMapViewModel>();
            DotMapUC.DataContext = NavService.Services!.GetRequiredKeyedService<DotMapViewModel>("TTV");
        }
    }
}
