using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Controls.ViewModels.Motion;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Camera;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using JZNB.AOI.Controls.ViewModels.CameraDebugCali;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace JZNB.AOI.Controls.Views.CameraDebugCali
{
    /// <summary>
    /// 像元尺寸标定
    /// </summary>
    public partial class PixelSizeCaliView : UserControl
    {
        public PixelSizeCaliView()
        {
            InitializeComponent();
            DataContext = NavService.Services?.GetService<PxielSizeCaliViewModel>();
        }
    }
}
