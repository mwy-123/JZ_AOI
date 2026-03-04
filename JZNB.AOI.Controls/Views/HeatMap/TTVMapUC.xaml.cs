using JZNB.AOI.Controls.ViewModels.HeatMap;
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

namespace JZNB.AOI.Controls.Views.HeatMap
{
    /// <summary>
    /// TTVMapUC.xaml 的交互逻辑
    /// </summary>
    public partial class TTVMapUC : UserControl
    {
        // 缩放相关常量
        private const double ZoomSpeed = 0.1;          // 缩放速度
        private const double MinScale = 1;           // 最小缩放比例
        private const double MaxScale = 5.0;           // 最大缩放比例

        // 平移相关变量
        private bool _isDragging;                      // 是否正在拖动
        private Point _lastMousePosition;              // 上一次鼠标位置
        public TTVMapUC()
        {
            InitializeComponent();
            // 判断是否处于设计模式
            if (System.ComponentModel.DesignerProperties.GetIsInDesignMode(this))
                return;
            this.DataContext = NavService.Services!.GetRequiredKeyedService<TTVMapViewModel>("Warpage");
            
        }

       
        #region 鼠标滚轮缩放事件
        /// <summary>
        /// 鼠标滚轮缩放
        /// </summary>
        private void MainCanvas_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            // 获取鼠标在ItemsControl内的位置
            Point mouseScreenPos = e.GetPosition(mainCanvas);

            // 计算新缩放比例
            double scaleDelta = e.Delta > 0 ? ZoomSpeed : -ZoomSpeed;
            double oldScale = scaleTransform.ScaleX;
            double newScale = Math.Clamp(oldScale + scaleDelta, MinScale, MaxScale);

            if (Math.Abs(newScale - oldScale) < 0.001) return;

            // 屏幕坐标转地图坐标
            Point mouseMapPos = new Point(
                (mouseScreenPos.X - translateTransform.X) / oldScale,
                (mouseScreenPos.Y - translateTransform.Y) / oldScale
            );

            // 应用新缩放
            scaleTransform.ScaleX = newScale;
            scaleTransform.ScaleY = newScale;

            // 重新计算平移，保持鼠标中心缩放
            translateTransform.X = mouseScreenPos.X - (mouseMapPos.X * newScale);
            translateTransform.Y = mouseScreenPos.Y - (mouseMapPos.Y * newScale);

            // 同步ViewModel的Scale值
            if (DataContext is TTVMapViewModel vm)
            {
                vm.Scale = newScale;
            }

            e.Handled = true;
        }

        #endregion

        #region 鼠标拖动平移
        private void MainCanvas_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            // 仅在点击非测量点时触发拖动
            if (e.OriginalSource is not Ellipse)
            {
                _isDragging = true;
                _lastMousePosition = e.GetPosition(mainCanvas);
                mainCanvas.CaptureMouse();
                mainCanvas.Cursor = Cursors.Hand;
                e.Handled = true;
            }
        }
       
        private void MainCanvas_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_isDragging)
            {
                _isDragging = false;
                mainCanvas.ReleaseMouseCapture();
                mainCanvas.Cursor = Cursors.Arrow;
                e.Handled = true;
            }
        }

        private void MainCanvas_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_isDragging) return;

            Point currentMousePosition = e.GetPosition(mainCanvas);
            double deltaX = currentMousePosition.X - _lastMousePosition.X;
            double deltaY = currentMousePosition.Y - _lastMousePosition.Y;

            // 应用平移到ItemsControl
            translateTransform.X += deltaX;
            translateTransform.Y += deltaY;

            _lastMousePosition = currentMousePosition;
            e.Handled = true;
        }

        #endregion

        private void MainCanvas_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            scaleTransform.ScaleX = 1.0;
            scaleTransform.ScaleY = 1.0;
            translateTransform.X = 0;
            translateTransform.Y = 0;

            if (DataContext is TTVMapViewModel vm)
            {
                vm.Scale = 1.0;
            }
        }


    }
}
