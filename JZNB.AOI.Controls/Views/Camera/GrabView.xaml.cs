using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Globals.Camera.Bopixels;
using JZNB.AOI.Logging;
using Microsoft.VisualBasic.FileIO;
using System;
using System.Collections.Generic;
using System.ComponentModel;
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

namespace JZNB.AOI.Controls.Views.Camera
{
    /// <summary>
    /// 采集控制模块 - 提供开始/停止采集、软触发功能
    /// </summary>
    public partial class GrabView : UserControl, INotifyPropertyChanged
    {
        #region 私有字段

        /// <summary>
        /// 默认的单次采集命令实例
        /// </summary>
        private ICommand defaultSingleGrabCommand;

        /// <summary>
        /// 默认的实时采集开始命令实例
        /// </summary>
        private ICommand defaultContinuousGrabCommand;

        /// <summary>
        /// 默认的实时采集停止命令实例
        /// </summary>
        private ICommand defaultStopContinuousGrabCommand;

        /// <summary>
        /// 默认的IO采集开始命令实例
        /// </summary>
        private ICommand defaultIOGrabCommand;

        /// <summary>
        /// 默认的IO采集停止命令实例
        /// </summary>
        private ICommand defaultStopIOGrabCommand;

        #endregion

        #region 依赖属性
        /// <summary>
        /// 当前选择的相机
        /// </summary>
        public static readonly DependencyProperty SelectedCameraProperty =
            DependencyProperty.Register(
                nameof(SelectedCamera), 
                typeof(ICamera), 
                typeof(GrabView), 
                new FrameworkPropertyMetadata(
                    null,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnSelectedCameraChanged));
        public ICamera? SelectedCamera
        {
            get { return (ICamera)GetValue(SelectedCameraProperty); }
            set { SetValue(SelectedCameraProperty, value); }
        }

        /// <summary>
        /// 单次采集命令
        /// </summary>
        public static readonly DependencyProperty SingleGrabCommandProperty =
            DependencyProperty.Register(
                nameof(SingleGrabCommand),
                typeof(ICommand),
                typeof(GrabView),
                new PropertyMetadata(null, (d, e) =>
                ((GrabView)d).OnPropertyChanged(nameof(CheckSingleGrabCommand))));

        public ICommand? SingleGrabCommand
        {
            get => (ICommand?)GetValue(SingleGrabCommandProperty);
            set => SetValue(SingleGrabCommandProperty, value);
        }

        /// <summary>
        /// 实时采集开始命令
        /// </summary>
        public static readonly DependencyProperty ContinuousGrabCommandProperty =
            DependencyProperty.Register(
                nameof(ContinuousGrabCommand),
                typeof(ICommand),
                typeof(GrabView),
                new PropertyMetadata(null, (d, e) =>
                ((GrabView)d).OnPropertyChanged(nameof(CheckContinuousGrabCommand))));

        public ICommand? ContinuousGrabCommand
        {
            get => (ICommand?)GetValue(ContinuousGrabCommandProperty);
            set => SetValue(ContinuousGrabCommandProperty, value);
        }

        /// <summary>
        /// 实时采集停止命令
        /// </summary>
        public static readonly DependencyProperty StopContinuousGrabCommandProperty =
            DependencyProperty.Register(
                nameof(StopContinuousGrabCommand),
                typeof(ICommand),
                typeof(GrabView),
                new PropertyMetadata(null, (d, e) =>
                ((GrabView)d).OnPropertyChanged(nameof(CheckStopContinuousGrabCommand))));

        public ICommand? StopContinuousGrabCommand
        {
            get => (ICommand?)GetValue(StopContinuousGrabCommandProperty);
            set => SetValue(StopContinuousGrabCommandProperty, value);
        }

        /// <summary>
        /// IO采集开始命令
        /// </summary>
        public static readonly DependencyProperty IOGrabCommandProperty =
            DependencyProperty.Register(
                nameof(IOGrabCommand), 
                typeof(ICommand), 
                typeof(GrabView), 
                new PropertyMetadata(null, (d, e) =>
                ((GrabView)d).OnPropertyChanged(nameof(CheckIOGrabCommand))));

        public ICommand? IOGrabCommand
        {
            get { return (ICommand)GetValue(IOGrabCommandProperty); }
            set { SetValue(IOGrabCommandProperty, value); }
        }

        /// <summary>
        /// IO采集停止命令
        /// </summary>
        public static readonly DependencyProperty StopIOGrabCommandProperty =
            DependencyProperty.Register(
                nameof(StopIOGrabCommand), 
                typeof(ICommand), 
                typeof(GrabView), 
                new PropertyMetadata(null, (d, e) =>
                ((GrabView)d).OnPropertyChanged(nameof(CheckStopIOGrabCommand))));

        public ICommand? StopIOGrabCommand
        {
            get { return (ICommand)GetValue(StopIOGrabCommandProperty); }
            set { SetValue(StopIOGrabCommandProperty, value); }
        }


        /// <summary>
        /// 相机选择变更命令
        /// </summary>
        public static readonly DependencyProperty SelectionChangedCommandProperty =
            DependencyProperty.Register(
                nameof(SelectionChangedCommand),
                typeof(ICommand),
                typeof(GrabView),
                new PropertyMetadata(null));

        public ICommand? SelectionChangedCommand
        {
            get => (ICommand?)GetValue(SelectionChangedCommandProperty);
            set => SetValue(SelectionChangedCommandProperty, value);
        }


        /// <summary>
        /// 有效的单次采集命令 - 优先使用外部绑定的命令，否则使用默认命令
        /// </summary>
        public ICommand CheckSingleGrabCommand => SingleGrabCommand ?? defaultSingleGrabCommand;

        /// <summary>
        /// 有效的实时采集开始命令 - 优先使用外部绑定的命令，否则使用默认命令
        /// </summary>
        public ICommand CheckContinuousGrabCommand => ContinuousGrabCommand ?? defaultContinuousGrabCommand;

        /// <summary>
        /// 有效的实时采集停止命令 - 优先使用外部绑定的命令，否则使用默认命令
        /// </summary>
        public ICommand CheckStopContinuousGrabCommand => StopContinuousGrabCommand ?? defaultStopContinuousGrabCommand;

        /// <summary>
        /// 有效的IO采集开始命令 - 优先使用外部绑定的命令，否则使用默认命令
        /// </summary>
        public ICommand CheckIOGrabCommand => IOGrabCommand ?? defaultIOGrabCommand;

        /// <summary>
        /// 有效的IO采集停止命令 - 优先使用外部绑定的命令，否则使用默认命令
        /// </summary>
        public ICommand CheckStopIOGrabCommand => StopIOGrabCommand ?? defaultStopIOGrabCommand;



        /// <summary>
        /// 是否显示触发按钮
        /// </summary>
        public static readonly DependencyProperty ShowTriggerButtonProperty =
            DependencyProperty.Register(
                nameof(ShowTriggerButton),
                typeof(bool),
                typeof(GrabView),
                new PropertyMetadata(true));

        public bool ShowTriggerButton
        {
            get => (bool)GetValue(ShowTriggerButtonProperty);
            set => SetValue(ShowTriggerButtonProperty, value);
        }

        /// <summary>
        /// 单次采集按钮是否可用（只读）
        /// </summary>
        public static readonly DependencyProperty IsSingleGrabEnabledProperty =
            DependencyProperty.Register(
                nameof(IsSingleGrabEnabled),
                typeof(bool),
                typeof(GrabView),
                new PropertyMetadata(false));

        public bool IsSingleGrabEnabled
        {
            get => (bool)GetValue(IsSingleGrabEnabledProperty);
            private set => SetValue(IsSingleGrabEnabledProperty, value);
        }

        /// <summary>
        /// 实时采集开始按钮是否可用（只读）
        /// </summary>
        public static readonly DependencyProperty IsContinuousGrabEnabledProperty =
            DependencyProperty.Register(
                nameof(IsContinuousGrabEnabled),
                typeof(bool),
                typeof(GrabView),
                new PropertyMetadata(false));

        public bool IsContinuousGrabEnabled
        {
            get => (bool)GetValue(IsContinuousGrabEnabledProperty);
            private set => SetValue(IsContinuousGrabEnabledProperty, value);
        }

        /// <summary>
        /// 实时采集开始按钮是否可见（只读）
        /// </summary>
        public static readonly DependencyProperty IsContinuousStartVisibleProperty =
            DependencyProperty.Register(
                nameof(IsContinuousStartVisible),
                typeof(bool),
                typeof(GrabView),
                new PropertyMetadata(true));

        public bool IsContinuousStartVisible
        {
            get => (bool)GetValue(IsContinuousStartVisibleProperty);
            private set => SetValue(IsContinuousStartVisibleProperty, value);
        }

        /// <summary>
        /// 实时采集停止按钮是否可见（只读）
        /// </summary>
        public static readonly DependencyProperty IsContinuousStopVisibleProperty =
            DependencyProperty.Register(
                nameof(IsContinuousStopVisible),
                typeof(bool),
                typeof(GrabView),
                new PropertyMetadata(false));

        public bool IsContinuousStopVisible
        {
            get => (bool)GetValue(IsContinuousStopVisibleProperty);
            private set => SetValue(IsContinuousStopVisibleProperty, value);
        }

        /// <summary>
        /// IO采集开始按钮是否可用（只读）
        /// </summary>
        public static readonly DependencyProperty IsIOGrabEnabledProperty =
            DependencyProperty.Register(
                nameof(IsIOGrabEnabled),
                typeof(bool),
                typeof(GrabView),
                new PropertyMetadata(false));

        public bool IsIOGrabEnabled
        {
            get => (bool)GetValue(IsIOGrabEnabledProperty);
            private set => SetValue(IsIOGrabEnabledProperty, value);
        }

        /// <summary>
        /// IO采集开始按钮是否可见（只读）
        /// </summary>
        public static readonly DependencyProperty IsIOStartVisibleProperty =
            DependencyProperty.Register(
                nameof(IsIOStartVisible),
                typeof(bool),
                typeof(GrabView),
                new PropertyMetadata(true));

        public bool IsIOStartVisible
        {
            get => (bool)GetValue(IsIOStartVisibleProperty);
            private set => SetValue(IsIOStartVisibleProperty, value);
        }

        /// <summary>
        /// IO采集停止按钮是否可见（只读）
        /// </summary>
        public static readonly DependencyProperty IsIOStopVisibleProperty =
            DependencyProperty.Register(
                nameof(IsIOStopVisible),
                typeof(bool),
                typeof(GrabView),
                new PropertyMetadata(false));

        public bool IsIOStopVisible
        {
            get => (bool)GetValue(IsIOStopVisibleProperty);
            private set => SetValue(IsIOStopVisibleProperty, value);
        }
        #endregion

        #region 路由事件

        /// <summary>
        /// 采集状态变更事件
        /// </summary>
        public static readonly RoutedEvent GrabStateChangedEvent =
            EventManager.RegisterRoutedEvent(
                nameof(GrabStateChanged),
                RoutingStrategy.Bubble,  //冒泡事件
                typeof(RoutedPropertyChangedEventHandler<bool>),
                typeof(GrabView));

        public event RoutedPropertyChangedEventHandler<bool> GrabStateChanged
        {
            add => AddHandler(GrabStateChangedEvent, value);
            remove => RemoveHandler(GrabStateChangedEvent, value);
        }

        /// <summary>
        /// 相机选择变更事件
        /// </summary>
        public static readonly RoutedEvent CameraSelectionChangedEvent =
            EventManager.RegisterRoutedEvent(
                nameof(CameraSelectionChanged),    // 事件名称
                RoutingStrategy.Bubble,                     // 冒泡策略：向上传递
                typeof(RoutedPropertyChangedEventHandler<ICamera>),   // 处理器类型
                typeof(GrabView));

        public event RoutedPropertyChangedEventHandler<ICamera> CameraSelectionChanged
        {
            add => AddHandler(CameraSelectionChangedEvent, value);
            remove => RemoveHandler(CameraSelectionChangedEvent, value);
        }

        #endregion

        #region 构造函数

        public GrabView()
        {
            // 初始化默认命令
            defaultSingleGrabCommand = new RelayCommand(ExecuteSingleGrab);
            defaultContinuousGrabCommand = new RelayCommand(ExecuteContinuousGrab);
            defaultStopContinuousGrabCommand = new RelayCommand(ExecuteStopContinuousGrab);
            defaultIOGrabCommand = new RelayCommand(ExecuteIOGrab);
            defaultStopIOGrabCommand = new RelayCommand(ExecuteStopIOGrab);
            InitializeComponent();
        }

        #endregion

        #region 依赖属性变更回调

        /// <summary>
        /// 当前选择相机属性变化
        /// </summary>
        /// <param name="d"></param>
        /// <param name="e"></param>
        private static void OnSelectedCameraChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not GrabView control) return;

            var oldCamera = e.OldValue as ICamera;
            var newCamera = e.NewValue as ICamera;

            // 3. 更新按钮状态
            control.UpdateButtonStates();

            // 1. 触发路由事件（保持向后兼容）
            var routedArgs = new RoutedPropertyChangedEventArgs<ICamera>(
                oldCamera,
                newCamera,
                CameraSelectionChangedEvent); // 向上冒泡
            control.RaiseEvent(routedArgs);

            // 2. 执行命令 - 始终传递完整参数
            var command = control.SelectionChangedCommand;
            if (command == null) return;

            if (command.CanExecute(routedArgs))  // 检查命令是否可执行
            {
                command.Execute(routedArgs);  // 执行命令，传递完整参数
            }


        }

        /// <summary>
        /// 更新按钮状态
        /// </summary>
        private void UpdateButtonStates()
        {
            bool isConnected = SelectedCamera?.IsConnected ?? false;
            
            IsSingleGrabEnabled = isConnected && SelectedCamera.Config.CollectMode != CollectMode.Software;
            IsContinuousGrabEnabled = isConnected && SelectedCamera.Config.CollectMode != CollectMode.FreeRun;
            IsContinuousStartVisible = SelectedCamera.Config.CollectMode != CollectMode.FreeRun;
            IsContinuousStopVisible = SelectedCamera.Config.CollectMode == CollectMode.FreeRun;
            IsIOGrabEnabled = isConnected && SelectedCamera.Config.CollectMode != CollectMode.Hardware;
            IsIOStartVisible = SelectedCamera.Config.CollectMode != CollectMode.Hardware;
            IsIOStopVisible = SelectedCamera.Config.CollectMode == CollectMode.Hardware;
        }

        /// <summary>
        /// 执行单次采集命令
        /// </summary>
        private async void ExecuteSingleGrab()
        {
            if (SelectedCamera == null || !SelectedCamera.IsConnected)
            {
                return;
            }

            try
            {
                SelectedCamera.Config.CollectMode = CollectMode.Software;
                UpdateButtonStates();

                switch (SelectedCamera)
                {
                    case BopixelCamera bopixelCamera:
                        if (bopixelCamera.ConfigureSoftwareTriggerMode(framePeriodUs:SelectedCamera
                            .Config.DeviceFramePeriod, exposurePulseUs:SelectedCamera.Config.ExposureTime))
                        {
                            SelectedCamera.Config.TriggerMode = TriggerMode.On;
                            SelectedCamera.Config.TriggerSource = TriggerSource.Software;
                        }
                        break;
                }

                bool result = await Task.Run(() => SelectedCamera.StartGrabbing());
                if (result)
                {
                    SelectedCamera.IsGrabbing = true;
                }
                else
                {
                    MessageBox.Show("启动采集失败", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }

                SelectedCamera.TriggerOnce();

                SelectedCamera.Config.CollectMode = CollectMode.None;
                UpdateButtonStates();
            }
            catch (Exception ex)
            {
                SelectedCamera.Config.CollectMode = CollectMode.None;
                UpdateButtonStates();
                LogService.Instance.Error($"单次采集失败: {ex.Message}", "GrabView");
            }
        }

        /// <summary>
        /// 执行实时采集开始命令
        /// </summary>
        private async void ExecuteContinuousGrab()
        {
            if (SelectedCamera == null || !SelectedCamera.IsConnected)
            {
                return;
            }

            try
            {
                SelectedCamera.Config.CollectMode = CollectMode.FreeRun;
                UpdateButtonStates();

                // 设置自由运行模式
                switch (SelectedCamera)
                {
                    case BopixelCamera bopixelCamera:
                        if (bopixelCamera.ConfigureFreeRunMode())
                        {
                            bopixelCamera.Config.TriggerMode = TriggerMode.Off;
                        }
                        break;
                }

                bool result = await Task.Run(() => SelectedCamera.StartGrabbing());
                if (result)
                {
                    SelectedCamera.IsGrabbing = true;
                }
                else
                {
                    MessageBox.Show("启动采集失败", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                SelectedCamera.Config.CollectMode = CollectMode.None;
                UpdateButtonStates();
                // 这里可以添加日志记录
            }
        }

        /// <summary>
        /// 执行实时采集停止命令
        /// </summary>
        private async void ExecuteStopContinuousGrab()
        {
            if (SelectedCamera == null || !SelectedCamera.IsConnected)
            {
                return;
            }

            try
            {
                // 停止采集
                bool result = await Task.Run(() => SelectedCamera.StopGrabbing());

                if (result)
                {
                    SelectedCamera.IsGrabbing = false;
                }
                else
                {
                    MessageBox.Show("停止采集失败", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                SelectedCamera.Config.CollectMode = CollectMode.None;
                UpdateButtonStates();
            }
            catch (Exception ex)
            {
                SelectedCamera.Config.CollectMode = CollectMode.None;
                UpdateButtonStates();
                // 这里可以添加日志记录
            }
        }

        /// <summary>
        /// 执行IO采集开始命令
        /// </summary>
        private async void ExecuteIOGrab()
        {
            if (SelectedCamera == null || !SelectedCamera.IsConnected)
            {
                return;
            }

            try
            {
                SelectedCamera.Config.CollectMode = CollectMode.Hardware;
                UpdateButtonStates();

                switch (SelectedCamera)
                {
                    case BopixelCamera bopixelCamera:
                        if (bopixelCamera.ConfigureCameraIoHardwareTriggerMode("Line1"))
                        {
                            SelectedCamera.Config.TriggerMode = TriggerMode.On;
                            SelectedCamera.Config.TriggerSource = TriggerSource.Line1;
                        }
                        break;
                }

                bool result = await Task.Run(() => SelectedCamera.StartGrabbing());
                if (result)
                {
                    SelectedCamera.IsGrabbing = true;
                }
                else
                {
                    MessageBox.Show("启动采集失败", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                SelectedCamera.Config.CollectMode = CollectMode.None;
                UpdateButtonStates();
                // 这里可以添加日志记录
            }
        }

        /// <summary>
        /// 执行IO采集停止命令
        /// </summary>
        private async void ExecuteStopIOGrab()
        {
            if (SelectedCamera == null || !SelectedCamera.IsConnected)
            {
                return;
            }

            ExecuteStopContinuousGrab();
        }

        #endregion

        #region INotifyPropertyChanged
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
        #endregion

        #region 公共方法

        #endregion
    }
}
