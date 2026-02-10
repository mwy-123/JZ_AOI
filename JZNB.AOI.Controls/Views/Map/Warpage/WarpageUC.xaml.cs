using JZNB.AOI.Controls.ViewModels.Map;
using JZNB.AOI.NavContainer;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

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
            DataContext= NavService.Services!.GetRequiredService<WarpageViewModel>();
            WarpageHeatMap.DataContext = NavService.Services!.GetKeyedService<HeatMapViewModel>("Warpage")!;
        }
    }
}
