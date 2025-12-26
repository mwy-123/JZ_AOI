using JZNB.AOI.Controls.ViewModels.CameraDebugCali;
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

namespace JZNB.AOI.Controls.Views.CameraDebugCali
{
    /// <summary>
    /// SOH调整标定板与轴的运动平面的共面度 界面
    /// </summary>
    public partial class SOHAdjustCoplanarityView : UserControl
    {
        public SOHAdjustCoplanarityView()
        {
            InitializeComponent();
            DataContext = NavService.Services?.GetService<SOHAdjustCoplanarityViewMode>();
        }
    }
}
