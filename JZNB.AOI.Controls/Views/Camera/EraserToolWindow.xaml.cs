using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.Camera;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace JZNB.AOI.Controls.Views.Camera
{
    public partial class EraserToolWindow : UserControl
    {
        private EraserToolWindowViewModel ViewModel => DataContext as EraserToolWindowViewModel;

        public EraserToolWindow()
        {
            InitializeComponent();

            Loaded += EraserToolWindow_Loaded;
            Unloaded += EraserToolWindow_Unloaded;
        }

        private void EraserToolWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (ViewModel != null)
            {
                // 设置 HWindow
                ViewModel.HWindow = HalconWindow.HalconWindow;

                // 注入刷新显示的委托
                ViewModel.RefreshDisplayAction = RefreshDisplay;

                // 注入更新画笔预览的委托
                ViewModel.UpdateBrushPreviewAction = UpdateBrushPreview;
            }

            // 注册 Halcon 窗口的鼠标事件
            HalconWindow.HMouseDown += HalconWindow_HMouseDown;
            HalconWindow.HMouseMove += HalconWindow_HMouseMove;
            HalconWindow.HMouseUp += HalconWindow_HMouseUp;

            // 注册 WPF 鼠标事件（用于离开/进入检测）
            HalconWindow.MouseLeave += HalconWindow_MouseLeave;
            HalconWindow.MouseEnter += HalconWindow_MouseEnter;

            // 监听画笔大小变化
            if (ViewModel != null)
            {
                ViewModel.PropertyChanged += ViewModel_PropertyChanged;
            }
        }

        private void EraserToolWindow_Unloaded(object sender, RoutedEventArgs e)
        {
            // 取消注册事件
            HalconWindow.HMouseDown -= HalconWindow_HMouseDown;
            HalconWindow.HMouseMove -= HalconWindow_HMouseMove;
            HalconWindow.HMouseUp -= HalconWindow_HMouseUp;
            HalconWindow.MouseLeave -= HalconWindow_MouseLeave;
            HalconWindow.MouseEnter -= HalconWindow_MouseEnter;

            if (ViewModel != null)
            {
                ViewModel.PropertyChanged -= ViewModel_PropertyChanged;
                ViewModel.Cleanup();
            }
        }

        private void ViewModel_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ViewModel.BrushSize))
            {
                UpdateBrushPreviewSize();
            }
            else if (e.PropertyName == nameof(ViewModel.IsBrushMode))
            {
                // 更新鼠标光标
                if (ViewModel.IsBrushMode)
                {
                    HalconWindow.Cursor = Cursors.Cross;
                }
                else
                {
                    HalconWindow.Cursor = Cursors.Arrow;
                    BrushPreview.Visibility = Visibility.Collapsed;
                }
            }
        }

        // ========== Halcon 鼠标事件 ==========

        private void HalconWindow_HMouseDown(object sender, HSmartWindowControlWPF.HMouseEventArgsWPF e)
        {
            if (ViewModel == null) return;

            int button = e.Button == MouseButton.Left ? 1 : (e.Button == MouseButton.Right ? 2 : 0);
            ViewModel.OnMouseDown(e.Row, e.Column, button);
        }

        private void HalconWindow_HMouseMove(object sender, HSmartWindowControlWPF.HMouseEventArgsWPF e)
        {
            if (ViewModel == null) return;

            ViewModel.OnMouseMove(e.Row, e.Column);
        }

        private void HalconWindow_HMouseUp(object sender, HSmartWindowControlWPF.HMouseEventArgsWPF e)
        {
            if (ViewModel == null) return;

            int button = e.Button == MouseButton.Left ? 1 : (e.Button == MouseButton.Right ? 2 : 0);
            ViewModel.OnMouseUp(button);
        }

        private void HalconWindow_MouseLeave(object sender, MouseEventArgs e)
        {
            ViewModel?.OnMouseLeave();
            BrushPreview.Visibility = Visibility.Collapsed;
        }

        private void HalconWindow_MouseEnter(object sender, MouseEventArgs e)
        {
            ViewModel?.OnMouseEnter();
        }

        // ========== 画笔预览更新 ==========

        /// <summary>
        /// 更新画笔预览位置和可见性
        /// </summary>
        private void UpdateBrushPreview(double imageRow, double imageCol, bool isVisible)
        {
            if (!isVisible || ViewModel == null || !ViewModel.IsBrushMode)
            {
                BrushPreview.Visibility = Visibility.Collapsed;
                return;
            }

            try
            {
                // 将图像坐标转换为窗口坐标
                if (ViewModel.HWindow != null && ViewModel.EraserToolInfo?.Image != null)
                {
                    // 获取窗口和图像的映射关系
                    HalconWindow.HalconWindow.GetPart(out HTuple row1, out HTuple col1, out HTuple row2, out HTuple col2);

                    // 获取控件实际大小
                    double controlWidth = HalconWindow.ActualWidth;
                    double controlHeight = HalconWindow.ActualHeight;

                    // 计算缩放比例
                    double scaleX = controlWidth / (col2 - col1 + 1);
                    double scaleY = controlHeight / (row2 - row1 + 1);
                    double scale = Math.Min(scaleX, scaleY);

                    // 计算图像在控件中的偏移（居中显示时的偏移）
                    double imageDisplayWidth = (col2 - col1 + 1) * scale;
                    double imageDisplayHeight = (row2 - row1 + 1) * scale;
                    double offsetX = (controlWidth - imageDisplayWidth) / 2;
                    double offsetY = (controlHeight - imageDisplayHeight) / 2;

                    // 将图像坐标转换为控件坐标
                    double screenX = (imageCol - col1) * scale + offsetX;
                    double screenY = (imageRow - row1) * scale + offsetY;

                    // 计算画笔预览的大小（在屏幕上的像素大小）
                    double brushScreenSize = ViewModel.BrushSize * scale;

                    // 设置预览圆的大小和位置
                    BrushPreview.Width = brushScreenSize;
                    BrushPreview.Height = brushScreenSize;

                    Canvas.SetLeft(BrushPreview, screenX - brushScreenSize / 2);
                    Canvas.SetTop(BrushPreview, screenY - brushScreenSize / 2);

                    // 根据模式设置颜色
                    if (ViewModel.ErasertoolType == EraserToolType.Subtract)
                    {
                        BrushPreview.Stroke = (System.Windows.Media.Brush)FindResource("DangerBrush");
                        BrushPreview.Fill = new System.Windows.Media.SolidColorBrush(
                            System.Windows.Media.Color.FromArgb(32, 255, 0, 0));
                    }
                    else
                    {
                        BrushPreview.Stroke = (System.Windows.Media.Brush)FindResource("SuccessBrush");
                        BrushPreview.Fill = new System.Windows.Media.SolidColorBrush(
                            System.Windows.Media.Color.FromArgb(32, 0, 255, 0));
                    }

                    BrushPreview.Visibility = Visibility.Visible;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"UpdateBrushPreview Error: {ex.Message}");
                BrushPreview.Visibility = Visibility.Collapsed;
            }
        }

        /// <summary>
        /// 更新画笔预览大小
        /// </summary>
        private void UpdateBrushPreviewSize()
        {
            if (ViewModel == null || !ViewModel.IsBrushMode) return;

            try
            {
                if (ViewModel.HWindow != null)
                {
                    HalconWindow.HalconWindow.GetPart(out HTuple row1, out HTuple col1, out HTuple row2, out HTuple col2);

                    double controlWidth = HalconWindow.ActualWidth;
                    double controlHeight = HalconWindow.ActualHeight;

                    double scaleX = controlWidth / (col2 - col1 + 1);
                    double scaleY = controlHeight / (row2 - row1 + 1);
                    double scale = Math.Min(scaleX, scaleY);

                    double brushScreenSize = ViewModel.BrushSize * scale;

                    BrushPreview.Width = brushScreenSize;
                    BrushPreview.Height = brushScreenSize;
                }
            }
            catch { }
        }

        /// <summary>
        /// 刷新显示
        /// </summary>
        private void RefreshDisplay()
        {
            // 可以在这里添加额外的UI刷新逻辑
        }
    }
}