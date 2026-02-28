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
    /// WarpageMapUC.xaml 的交互逻辑
    /// </summary>
    public partial class WarpageMapUC : UserControl
    {
        public WarpageMapUC()
        {
            InitializeComponent();
            if (System.ComponentModel.DesignerProperties.GetIsInDesignMode(this))
                return;

            var viewModel = NavService.Services!.GetRequiredService<WarpageMapViewModel>();
            this.DataContext = viewModel;
        }

        private void MainImage_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            var position = e.GetPosition(mainImage);

            // 调用 ViewModel 的方法
            if (DataContext is WarpageMapViewModel vm)
            {

                if (vm.MapImage == null)
                    return;

                if (e.Delta > 0)
                {
                    vm.Scale *= 1.1;
                }
                else
                {
                    vm.Scale *= 0.9;
                }

                // 限制缩放范围
                vm.Scale = Math.Max(0.5, Math.Min(10, vm.Scale));

                scaleTransform.CenterX = position.X;
                scaleTransform.CenterY = position.Y;
                scaleTransform.ScaleX = vm.Scale;
                scaleTransform.ScaleY = vm.Scale;
            }
        }

        private void MainImage_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var position = e.GetPosition(mainCanvas);

            // 调用 ViewModel 的方法
            if (DataContext is WarpageMapViewModel vm)
            {
                vm.OnImageClick(position);
            }
        }

        private void MainImage_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (DataContext is WarpageMapViewModel vm)
            {
                vm.Scale = 1;
                scaleTransform.ScaleX = vm.Scale;
                scaleTransform.ScaleY = vm.Scale;
            }
               
        }
    }
}
