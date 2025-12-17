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
    /// RotationCenterCali.xaml 的交互逻辑
    /// </summary>
    public partial class RotationCenterCaliView : UserControl
    {
        public RotationCenterCaliView()
        {
            InitializeComponent();
            DataContext = NavService.Services?.GetService<RotationCenterCaliViewModel>();
        }
    }
}
