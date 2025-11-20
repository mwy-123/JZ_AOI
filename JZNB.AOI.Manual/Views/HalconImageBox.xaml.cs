using HalconDotNet;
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

namespace JZNB.AOI.Manual.Views
{
    /// <summary>
    /// HalconImageBox.xaml 的交互逻辑
    /// </summary>
    public partial class HalconImageBox : UserControl
    {
        #region 依赖属性

        // 源图像属性
        public static readonly DependencyProperty SrcImageProperty =
            DependencyProperty.Register("SrcImage", typeof(HObject), typeof(HalconImageBox),
                new PropertyMetadata(null, OnSrcImageChanged));

        public HObject SrcImage
        {
            get { return (HObject)GetValue(SrcImageProperty); }
            set { SetValue(SrcImageProperty, value); }
        }

        // 覆盖层列表
        public static readonly DependencyProperty ListOverlayProperty =
            DependencyProperty.Register("ListOverlay", typeof(System.Collections.IList),
                typeof(HalconImageBox), new PropertyMetadata(null, OnListOverlayChanged));

        public System.Collections.IList ListOverlay
        {
            get { return (System.Collections.IList)GetValue(ListOverlayProperty); }
            set { SetValue(ListOverlayProperty, value); }
        }

        // 灰度显示模式
        public static readonly DependencyProperty HImageGrayVisibilityProperty =
            DependencyProperty.Register("HImageGrayVisibility", typeof(bool), typeof(HalconImageBox),
                new PropertyMetadata(false, OnHImageGrayVisibilityChanged));

        public bool HImageGrayVisibility
        {
            get { return (bool)GetValue(HImageGrayVisibilityProperty); }
            set { SetValue(HImageGrayVisibilityProperty, value); }
        }

        #endregion

        #region 属性变更回调

        private static void OnSrcImageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (HalconImageBox)d;
            control.DisplayImage(e.NewValue as HObject);
        }

        private static void OnListOverlayChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (HalconImageBox)d;
            control.DisplayOverlays();
        }

        private static void OnHImageGrayVisibilityChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (HalconImageBox)d;
            control.UpdateDisplayMode();
        }

        #endregion

        public HalconImageBox()
        {
            InitializeComponent();
            InitializeHalcon();
        }

        private void InitializeHalcon()
        {
            try
            {
                //halconWindow.HalconWindow.SetColor("white");
                //halconWindow.HalconWindow.SetDraw("margin");
               // halconWindow.HalconWindow.SetLineWidth(2);
            }
            catch (System.Exception ex)
            {
                // 静默处理初始化错误
                System.Diagnostics.Debug.WriteLine($"Halcon 初始化失败: {ex.Message}");
            }
        }

        #region 公共方法

        /// <summary>
        /// 显示图像
        /// </summary>
        public void DisplayImage(HObject image)
        {
            if (image == null || !image.IsInitialized())
            {
                ClearDisplay();
                return;
            }

            try
            {
                halconWindow.HalconWindow.ClearWindow();

                if (HImageGrayVisibility)
                {
                    HObject grayImage;
                    HOperatorSet.Rgb1ToGray(image, out grayImage);
                    halconWindow.HalconWindow.DispObj(grayImage);
                    grayImage.Dispose();
                }
                else
                {
                    halconWindow.HalconWindow.DispObj(image);
                }
            }
            catch (System.Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"显示图像失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 显示图像和覆盖层
        /// </summary>
        public void DisplayImageWithOverlay(HObject image, HObject overlay)
        {
            if (image == null || !image.IsInitialized()) return;

            try
            {
                halconWindow.HalconWindow.ClearWindow();
                halconWindow.HalconWindow.DispObj(image);

                if (overlay != null && overlay.IsInitialized())
                {
                    halconWindow.HalconWindow.SetColor("red");
                    halconWindow.HalconWindow.DispObj(overlay);
                }
            }
            catch (System.Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"显示图像和覆盖层失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 添加覆盖层
        /// </summary>
        public void AddOverlay(HObject overlay)
        {
            if (overlay == null || !overlay.IsInitialized()) return;

            try
            {
                halconWindow.HalconWindow.SetColor("green");
                halconWindow.HalconWindow.DispObj(overlay);
            }
            catch (System.Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"添加覆盖层失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 清除显示
        /// </summary>
        public void ClearDisplay()
        {
            try
            {
                halconWindow.HalconWindow.ClearWindow();
            }
            catch (System.Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"清除显示失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 设置显示颜色
        /// </summary>
        public void SetDisplayColor(string color)
        {
            try
            {
                halconWindow.HalconWindow.SetColor(color);
            }
            catch (System.Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"设置颜色失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 设置绘制模式
        /// </summary>
        public void SetDrawMode(string drawMode)
        {
            try
            {
                halconWindow.HalconWindow.SetDraw(drawMode);
            }
            catch (System.Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"设置绘制模式失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 设置线宽
        /// </summary>
        public void SetLineWidth(int lineWidth)
        {
            try
            {
                halconWindow.HalconWindow.SetLineWidth(lineWidth);
            }
            catch (System.Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"设置线宽失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 自适应窗口显示
        /// </summary>
        public void FitToWindow()
        {
            try
            {
                if (SrcImage != null && SrcImage.IsInitialized())
                {
                    HTuple row = 0, col = 0, width, height;
                    HOperatorSet.GetImageSize(SrcImage, out width, out height);
                    halconWindow.HalconWindow.SetPart(row, col, height - 1, width - 1);
                    halconWindow.HalconWindow.DispObj(SrcImage);
                }
            }
            catch (System.Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"适应窗口失败: {ex.Message}");
            }
        }

        #endregion

        #region 私有方法

        private void DisplayOverlays()
        {
            if (ListOverlay == null) return;

            try
            {
                string[] colors = { "red", "green", "blue", "yellow", "cyan", "magenta" };
                int colorIndex = 0;

                foreach (var overlay in ListOverlay)
                {
                    if (overlay is HObject hObject && hObject.IsInitialized())
                    {
                        halconWindow.HalconWindow.SetColor(colors[colorIndex % colors.Length]);
                        halconWindow.HalconWindow.DispObj(hObject);
                        colorIndex++;
                    }
                }
            }
            catch (System.Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"显示覆盖层失败: {ex.Message}");
            }
        }

        private void UpdateDisplayMode()
        {
            if (SrcImage != null && SrcImage.IsInitialized())
            {
                DisplayImage(SrcImage);
            }
        }

        #endregion
    }
}
