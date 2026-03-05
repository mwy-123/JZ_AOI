using JZNB.AOI.Controls.ViewModels.Warpage;
using JZNB.AOI.NavContainer;
using Microsoft.Extensions.DependencyInjection;
using System.Windows.Controls;
using System.Windows.Input;

namespace JZNB.AOI.Controls.Views.Warpage
{
    /// <summary>
    /// WaferImageUC.xaml 的交互逻辑
    /// </summary>
    public partial class WaferImageUC : UserControl
    {
        public WaferImageUC()
        {
            InitializeComponent();
            if (System.ComponentModel.DesignerProperties.GetIsInDesignMode(this))
                return;

            var viewModel = NavService.Services!.GetRequiredService<WaferImageViewModel>();
            this.DataContext = viewModel;
        }
        private void MainImage_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            var position = e.GetPosition(mainImage);

            // 调用 ViewModel 的方法
            if (DataContext is WaferImageViewModel vm)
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
            if (DataContext is WaferImageViewModel vm)
            {
                vm.OnImageClick(position);
            }
        }

        private void MainImage_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (DataContext is WaferImageViewModel vm)
            {
                vm.Scale = 1;
                scaleTransform.ScaleX = vm.Scale;
                scaleTransform.ScaleY = vm.Scale;
            }

        }
    }
}
