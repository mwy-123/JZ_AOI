using JZNB.AOI.Controls.ViewModels.HeatMap;
using JZNB.AOI.Controls.ViewModels.Map;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe.TTV.ViewModel;
using JZNB.AOI.Recipe.Warpage.ViewModel;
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

namespace JZNB.AOI.Recipe.TTV.Views
{
    /// <summary>
    /// TTVMeasureEditView.xaml 的交互逻辑
    /// </summary>
    public partial class TTVMeasureEditView : UserControl
    {
        public TTVMeasureEditView( TTVMeasureEditViewModel ttvViewModel)
        {
            InitializeComponent();
            TTVHeatMap.DataContext = NavService.Services?.GetKeyedService<HeatMapViewModel>("TTV")!;
        }
    }
}
