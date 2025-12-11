using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Camera;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace JZNB.AOI.Controls.Views.Camera
{
    public partial class SelectCameraView : UserControl, INotifyPropertyChanged
    {
        #region 私有字段
        /// <summary>
        /// 相机服务实例，用于获取/管理相机
        /// </summary>
        private ICameraService? cameraService;

        /// <summary>
        /// 默认的刷新命令实例
        /// </summary>
        private ICommand defaultRefreshCommand;

        #endregion

        #region 依赖属性

        /// <summary>
        /// 相机数据源 - 绑定到ComboBox的ItemsSource
        /// </summary>
        public static readonly DependencyProperty CameraSourceProperty =
            DependencyProperty.Register(
                nameof(CameraSource),
                typeof(ObservableCollection<ICamera>),
                typeof(SelectCameraView),
                new PropertyMetadata(null));

        public ObservableCollection<ICamera>? CameraSource
        {
            get => (ObservableCollection<ICamera>?)GetValue(CameraSourceProperty);
            set => SetValue(CameraSourceProperty, value);
        }

        /// <summary>
        /// 选中的相机
        /// </summary>
        public static readonly DependencyProperty SelectedCameraProperty =
            DependencyProperty.Register(
                nameof(SelectedCamera),
                typeof(ICamera),                   // 属性类型 单个相机对象
                typeof(SelectCameraView),
                new FrameworkPropertyMetadata(  // 使用Framework元数据（功能更多）
                    null,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,  // 默认双向绑定
                    OnSelectedCameraChanged));   // 值变更回调函数

        public ICamera? SelectedCamera
        {
            get => (ICamera?)GetValue(SelectedCameraProperty);
            set
            {
                SetValue(SelectedCameraProperty, value);
                SelectedCameraKey = SelectedCamera?.GetKey();
            }
        }
        /// <summary>
        /// 选中的相机Key
        /// </summary>
        public static readonly DependencyProperty SelectedCameraKeyProperty =
            DependencyProperty.Register(
                nameof(SelectedCameraKey),
                typeof(string),                   // 属性类型 单个相机对象
                typeof(SelectCameraView),
                new FrameworkPropertyMetadata(  // 使用Framework元数据（功能更多）
                    null,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,  // 默认双向绑定
                    OnSelectedCameraChanged));   // 值变更回调函数

        public string SelectedCameraKey
        {
            get => (string)GetValue(SelectedCameraKeyProperty);
            set 
            {
                if (value == null)
                    return;
                if(value != SelectedCameraKey)
                {
                    SetValue(SelectedCameraKeyProperty, value);
                }
                if(SelectedCamera.GetKey() != value)
                {
                    SelectedCamera = cameraService.GetCamera(value);
                }
                
            } 
        }

        /// <summary>
        /// 相机Key列表
        /// </summary>
        public static readonly DependencyProperty CameraKeysProperty =
            DependencyProperty.Register(
                nameof(CameraKeys),
                typeof(List<string>),
                typeof(SelectCameraView),
                new PropertyMetadata(null, OnCameraKeysChanged));

        public List<string>? CameraKeys
        {
            get => (List<string>?)GetValue(CameraKeysProperty);
            set => SetValue(CameraKeysProperty, value);
        }

        /// <summary>
        /// 刷新命令
        /// </summary>
        public static readonly DependencyProperty RefreshCommandProperty =
            DependencyProperty.Register(
                nameof(RefreshCommand),
                typeof(ICommand),
                typeof(SelectCameraView),
                new PropertyMetadata(null,(d,e) => ((SelectCameraView)d).OnPropertyChanged(nameof(EffectiveRefreshCommand))));

        public ICommand? RefreshCommand
        {
            get => (ICommand?)GetValue(RefreshCommandProperty);
            set => SetValue(RefreshCommandProperty, value);
        }

        /// <summary>
        /// 有效的刷新命令（优先使用外部命令）
        /// </summary>
        public ICommand EffectiveRefreshCommand => RefreshCommand ?? defaultRefreshCommand;

        /// <summary>
        /// 是否显示刷新按钮
        /// </summary>
        public static readonly DependencyProperty ShowRefreshButtonProperty =
            DependencyProperty.Register(
                nameof(ShowRefreshButton),
                typeof(bool),
                typeof(SelectCameraView),
                new PropertyMetadata(true));

        public bool ShowRefreshButton
        {
            get => (bool)GetValue(ShowRefreshButtonProperty);
            set => SetValue(ShowRefreshButtonProperty, value);
        }

        /// <summary>
        /// 是否自动加载相机列表
        /// </summary>
        public static readonly DependencyProperty AutoLoadCamerasProperty =
            DependencyProperty.Register(
                nameof(AutoLoadCameras),
                typeof(bool),
                typeof(SelectCameraView),
                new PropertyMetadata(false, OnAutoLoadCamerasChanged));

        public bool AutoLoadCameras
        {
            get => (bool)GetValue(AutoLoadCamerasProperty);
            set => SetValue(AutoLoadCamerasProperty, value);
        }

        /// <summary>
        /// ComboBox显示成员路径
        /// </summary>
        public static readonly DependencyProperty DisplayMemberPathProperty =
            DependencyProperty.Register(
                nameof(DisplayMemberPath),
                typeof(string),
                typeof(SelectCameraView),
                new PropertyMetadata("Config.Name"));

        public string DisplayMemberPath
        {
            get => (string)GetValue(DisplayMemberPathProperty);
            set => SetValue(DisplayMemberPathProperty, value);
        }

        /// <summary>
        /// ComboBox宽度
        /// </summary>
        public static readonly DependencyProperty ComboBoxWidthProperty =
            DependencyProperty.Register(
                nameof(ComboBoxWidth),
                typeof(double),
                typeof(SelectCameraView),
                new PropertyMetadata(180.0));

        public double ComboBoxWidth
        {
            get => (double)GetValue(ComboBoxWidthProperty);
            set => SetValue(ComboBoxWidthProperty, value);
        }

        #endregion

        #region 命令依赖属性

        /// <summary>
        /// 相机选择变更命令
        /// </summary>
        public static readonly DependencyProperty SelectionChangedCommandProperty =
            DependencyProperty.Register(
                nameof(SelectionChangedCommand),
                typeof(ICommand),
                typeof(SelectCameraView),
                new PropertyMetadata(null));

        public ICommand? SelectionChangedCommand
        {
            get => (ICommand?)GetValue(SelectionChangedCommandProperty);
            set => SetValue(SelectionChangedCommandProperty, value);
        }

        #endregion

        #region 路由事件

        /// <summary>
        /// 相机选择变更事件
        /// </summary>
        public static readonly RoutedEvent CameraSelectionChangedEvent =
            EventManager.RegisterRoutedEvent(
                nameof(CameraSelectionChanged),    // 事件名称
                RoutingStrategy.Bubble,                     // 冒泡策略：向上传递
                typeof(RoutedPropertyChangedEventHandler<ICamera>),   // 处理器类型
                typeof(SelectCameraView));

        public event RoutedPropertyChangedEventHandler<ICamera> CameraSelectionChanged
        {
            add => AddHandler(CameraSelectionChangedEvent, value);
            remove => RemoveHandler(CameraSelectionChangedEvent, value);
        }

        /// <summary>
        /// 请求刷新相机列表事件
        /// </summary>
        public static readonly RoutedEvent RequestRefreshCamerasEvent =
            EventManager.RegisterRoutedEvent(
                nameof(RequestRefreshCameras),    // 事件名称
                RoutingStrategy.Bubble,                     // 冒泡策略：向上传递
                typeof(RoutedPropertyChangedEventHandler<bool>),   // 处理器类型
                typeof(SelectCameraView));

        public event RoutedPropertyChangedEventHandler<bool> RequestRefreshCameras
        {
            add => AddHandler(RequestRefreshCamerasEvent, value);
            remove => RemoveHandler(RequestRefreshCamerasEvent, value);
        }



        /// <summary>
        /// 刷新完成事件
        /// </summary>
        public static readonly RoutedEvent RefreshCompletedEvent =
            EventManager.RegisterRoutedEvent(
                nameof(RefreshCompleted),
                RoutingStrategy.Bubble,
                typeof(RoutedEventHandler),  // 标准事件处理器
                typeof(SelectCameraView));

        public event RoutedEventHandler RefreshCompleted
        {
            add => AddHandler(RefreshCompletedEvent, value);
            remove => RemoveHandler(RefreshCompletedEvent, value);
        }

        #endregion

        #region 构造函数

        public SelectCameraView()
        {
            defaultRefreshCommand = new RelayCommand(ExecuteDefaultRefresh);
            InitializeComponent();
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        #endregion

        #region INotifyPropertyChanged

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        #endregion

        #region 核心刷新逻辑

        /// <summary>
        /// 默认刷新命令执行方法
        /// </summary>
        private void ExecuteDefaultRefresh()
        {
             if (AutoLoadCameras)
            {
                LoadCamerasFromService();
            }
            else if (CameraKeys != null && CameraKeys.Count > 0)
            {
                LoadCamerasFromKeys();
            }

            RaiseEvent(new RoutedEventArgs(RefreshCompletedEvent));
        }

        /// <summary>
        /// 检查 CameraSource 是否被外部绑定
        /// </summary>
        private bool IsCameraSourceBound()
        {
            // 检查是否有Binding对象 或 BindingExpression
            return BindingOperations.GetBinding(this, CameraSourceProperty) != null
                || BindingOperations.GetBindingExpression(this, CameraSourceProperty) != null;
        }

        #endregion

        #region 生命周期

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            cameraService = NavService.Services?.GetService<ICameraService>();

            // 如果启用自动加载且没有外部绑定数据源
            if (AutoLoadCameras && !IsCameraSourceBound())
            {
                LoadCamerasFromService();
            }
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            if (cameraService != null)
            {
                cameraService.CameraAdded -= OnCameraAdded;
                cameraService.CameraRemoved -= OnCameraRemoved;
            }
        }

        #endregion

        #region 私有方法

        /// <summary>
        /// 从服务加载相机列表
        /// </summary>
        private void LoadCamerasFromService()
        {
            cameraService ??= NavService.Services?.GetService<ICameraService>();

            if (cameraService != null)
            {
                var cameras = new ObservableCollection<ICamera>(cameraService.GetAllCameras());
                CameraSource = cameras;

                cameraService.CameraAdded -= OnCameraAdded;
                cameraService.CameraRemoved -= OnCameraRemoved;
                cameraService.CameraAdded += OnCameraAdded;
                cameraService.CameraRemoved += OnCameraRemoved;

                if (SelectedCamera == null && cameras.Count > 0)
                {
                    SelectedCamera = cameras.First();
                }
            }
        }

        /// <summary>
        /// 根据Key列表加载相机
        /// </summary>
        private void LoadCamerasFromKeys()
        {
            if (CameraKeys == null) return;

            cameraService ??= NavService.Services?.GetService<ICameraService>();
            if (cameraService == null) return;

            var cameras = new ObservableCollection<ICamera>();
            foreach (var key in CameraKeys)
            {
                if (cameraService.CheckCameraDictionaryExist(key))
                {
                    var camera = cameraService.GetCamera(key);
                    if (camera != null)
                    {
                        cameras.Add(camera);
                    }
                }
            }
            CameraSource = cameras;

            if (SelectedCamera == null && cameras.Count > 0)
            {
                SelectedCamera = cameras.First();
            }
        }

        private void OnCameraAdded(object? sender, ICamera camera)
        {
            Dispatcher.BeginInvoke(() =>
            {
                if (CameraSource != null && !CameraSource.Contains(camera))
                {
                    CameraSource.Add(camera);
                }
            });
        }

        private void OnCameraRemoved(object? sender, string cameraName)
        {
            Dispatcher.BeginInvoke(() =>
            {
                if (CameraSource != null)
                {
                    var camera = CameraSource.FirstOrDefault(c => c.Config.Name == cameraName);
                    if (camera != null)
                    {
                        CameraSource.Remove(camera);
                        if (SelectedCamera == camera)
                        {
                            SelectedCamera = CameraSource.FirstOrDefault();
                        }
                    }
                }
            });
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
            if (d is not SelectCameraView control) return;

            var oldCamera = e.OldValue as ICamera;
            var newCamera = e.NewValue as ICamera;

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


        private static void OnCameraKeysChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is SelectCameraView control && e.NewValue is List<string>)
            {
                control.LoadCamerasFromKeys();
            }
        }

        private static void OnAutoLoadCamerasChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is SelectCameraView control && e.NewValue is true)
            {
                control.LoadCamerasFromService();
            }
        }

        #endregion
    }

    /// <summary>
    /// 相机选择变更事件参数（用于 PassFullEventArgs=true 时）
    /// </summary>
    public class CameraSelectionChangedEventArgs
    {
        public ICamera? OldCamera { get; }  // 之前选中的相机
        public ICamera? NewCamera { get; } // 新选中的相机

        public CameraSelectionChangedEventArgs(ICamera? oldCamera, ICamera? newCamera)
        {
            OldCamera = oldCamera;
            NewCamera = newCamera;
        }
    }
}