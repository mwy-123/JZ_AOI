using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Logging;
using JZNB.AOI.Controls.ViewModels.Camera;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.NavContainer;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace JZNB.AOI.Controls.Views.Camera
{
    /// <summary>
    /// CameraView.xaml 的交互逻辑
    /// 简化版本 - 职责清晰，事件链简洁
    /// </summary>
    public partial class CameraView : UserControl
    {
        #region 私有字段

        private CameraViewModel? _viewModel;

        #endregion

        public string LogSource => "CameraView";

        #region 构造函数

        public CameraView()
        {
            InitializeComponent();

            _viewModel = NavService.Services?.GetRequiredService<CameraViewModel>();
            DataContext = _viewModel;

            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        #endregion

        #region 生命周期

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            // 订阅ViewModel事件
            if (_viewModel != null)
            {
                _viewModel.ImageArrived += OnImageArrived;
            }

            LogService.Instance.Debug("CameraView 已加载", LogSource);
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {

            // 取消订阅ViewModel事件
            if (_viewModel != null)
            {
                _viewModel.ImageArrived -= OnImageArrived;
            }

            LogService.Instance.Debug("CameraView 已卸载", LogSource);
        }

        #endregion

        #region ViewModel 事件处理
        /// <summary>
        /// 新图像到达 - 显示到ImageDisplayView
        /// </summary>
        private void OnImageArrived(HObject image)
        {
            if (image == null) return;
            Dispatcher.BeginInvoke(() => ImageDisplay?.DisplayImage(image));
        }
        #endregion

        #region 路由事件处理


        /// <summary>
        /// 刷新完成回调
        /// </summary>
        private void OnRefreshCompleted(object sender, RoutedEventArgs e)
        {
            System.Diagnostics.Debug.WriteLine("相机列表刷新完成！");
        }
        #endregion
    }
}