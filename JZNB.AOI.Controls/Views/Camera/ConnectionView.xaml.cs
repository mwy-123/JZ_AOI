using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Logging;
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
    /// 连接控制模块 - 提供相机连接/断开功能
    /// </summary>
    public partial class ConnectionView : UserControl, INotifyPropertyChanged
    {
        #region 私有字段
        private ICommand defaultConnectCommand;
        private ICommand defaultDisconnectCommand;
        private string LogSource = "ConnectionView";
        #endregion

        #region 依赖属性
        /// <summary>
        /// 当前选择的相机
        /// </summary>
        public static readonly DependencyProperty SelectCameraProperty =
            DependencyProperty.Register(
            nameof(SelectCamera),
            typeof(ICamera),
            typeof(ConnectionView),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, SelectCameraChanged));

        public ICamera SelectCamera
        {
            get { return (ICamera)GetValue(SelectCameraProperty); }
            set { SetValue(SelectCameraProperty, value); }
        }

        /// <summary>
        /// 是否已连接
        /// </summary>
        public static readonly DependencyProperty IsConnectedProperty =
            DependencyProperty.Register(
                nameof(IsConnected),
                typeof(bool),
                typeof(ConnectionView),
                new FrameworkPropertyMetadata(
                    false,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, //默认双向绑定
                    OnIsConnectedChanged));

        public bool IsConnected
        {
            get => (bool)GetValue(IsConnectedProperty);
            set => SetValue(IsConnectedProperty, value);
        }



        /// <summary>
        /// 连接按钮是否可用（只读，根据IsConnected计算）
        /// </summary>
        public static readonly DependencyProperty IsConnectEnabledProperty =
            DependencyProperty.Register(
                nameof(IsConnectEnabled),
                typeof(bool),
                typeof(ConnectionView),
                new PropertyMetadata(true));

        public bool IsConnectEnabled
        {
            get => (bool)GetValue(IsConnectEnabledProperty);
            private set => SetValue(IsConnectEnabledProperty, value);
        }

        /// <summary>
        /// 断开按钮是否可用（只读，根据IsConnected计算）
        /// </summary>
        public static readonly DependencyProperty IsDisconnectEnabledProperty =
            DependencyProperty.Register(
                nameof(IsDisconnectEnabled),
                typeof(bool),
                typeof(ConnectionView),
                new PropertyMetadata(true));

        public bool IsDisconnectEnabled
        {
            get => (bool)GetValue(IsDisconnectEnabledProperty);
            private set => SetValue(IsDisconnectEnabledProperty, value);
        }





        /// <summary>
        /// 是否正在操作
        /// </summary>
        public static readonly DependencyProperty IsBusyProperty =
            DependencyProperty.Register(
                nameof(IsBusy), 
                typeof(bool), 
                typeof(ConnectionView), 
                new PropertyMetadata(false));

        public bool IsBusy
        {
            get { return (bool)GetValue(IsBusyProperty); }
            set { SetValue(IsBusyProperty, value); }
        }

        #endregion


        #region 命令
        /// <summary>
        /// 连接命令
        /// </summary>
        public static readonly DependencyProperty ConnectCommandProperty =
            DependencyProperty.Register(
                nameof(ConnectCommand),
                typeof(ICommand),
                typeof(ConnectionView),
                new PropertyMetadata(null, (d, e) =>
                ((ConnectionView)d).OnPropertyChanged(nameof(CheckConnectCommand))));

        public ICommand? ConnectCommand
        {
            get => (ICommand?)GetValue(ConnectCommandProperty);
            set => SetValue(ConnectCommandProperty, value);
        }

        /// <summary>
        /// 断开命令
        /// </summary>
        public static readonly DependencyProperty DisconnectCommandProperty =
            DependencyProperty.Register(
                nameof(DisconnectCommand),
                typeof(ICommand),
                typeof(ConnectionView),
                new PropertyMetadata(null, (d, e) =>
                ((ConnectionView)d).OnPropertyChanged(nameof(CheckDisConnectCommand))));

        public ICommand? DisconnectCommand
        {
            get => (ICommand?)GetValue(DisconnectCommandProperty);
            set => SetValue(DisconnectCommandProperty, value);
        }

        /// <summary>
        /// 有效的连接命令  优先使用外部绑定的命令，否则使用默认命令
        /// </summary>
        public ICommand CheckConnectCommand => ConnectCommand ?? defaultConnectCommand;


        /// <summary>
        /// 有效的断开命令  优先使用外部绑定的命令，否则使用默认命令
        /// </summary>
        public ICommand CheckDisConnectCommand => DisconnectCommand ?? defaultDisconnectCommand;







        /// <summary>
        /// 相机连接状态变更命令
        /// </summary>
        public static readonly DependencyProperty ConnectStateCommandProperty =
            DependencyProperty.Register(
                nameof(ConnectStateCommand), 
                typeof(ICommand), 
                typeof(ConnectionView), 
                new PropertyMetadata(null));

        public ICommand ConnectStateCommand
        {
            get { return (ICommand)GetValue(ConnectStateCommandProperty); }
            set { SetValue(ConnectStateCommandProperty, value); }
        }
        #endregion

        #region 依赖属性变更回调

        private static void SelectCameraChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ConnectionView control)
            {
                var args = new RoutedPropertyChangedEventArgs<ICamera>(
                    e.OldValue as ICamera,
                    e.NewValue as ICamera,
                    CameraSelectionChangedEvent);
                control.RaiseEvent(args);
            }
        }
        #endregion


        #region 路由事件

        /// <summary>
        /// 连接状态变更事件
        /// </summary>
        public static readonly RoutedEvent ConnectionStateChangedEvent =
            EventManager.RegisterRoutedEvent(
                nameof(ConnectionStateChanged),
                RoutingStrategy.Bubble, //冒泡策略
                typeof(RoutedPropertyChangedEventHandler<bool>),
                typeof(ConnectionView));

        public event RoutedPropertyChangedEventHandler<bool> ConnectionStateChanged
        {
            add => AddHandler(ConnectionStateChangedEvent, value);
            remove => RemoveHandler(ConnectionStateChangedEvent, value);
        }


        /// <summary>
        /// 相机选择变更事件
        /// </summary>
        public static readonly RoutedEvent CameraSelectionChangedEvent =
            EventManager.RegisterRoutedEvent(
                nameof(CameraSelectionChanged),
                RoutingStrategy.Bubble,
                typeof(RoutedPropertyChangedEventHandler<ICamera>),
                typeof(ConnectionView));

        public event RoutedPropertyChangedEventHandler<ICamera> CameraSelectionChanged
        {
            add => AddHandler(CameraSelectionChangedEvent, value);
            remove => RemoveHandler(CameraSelectionChangedEvent, value);
        }
        #endregion

        #region 构造函数

        public ConnectionView()
        {
            defaultConnectCommand = new AsyncRelayCommand(DefaultConnect);
            defaultDisconnectCommand = new AsyncRelayCommand(DefaultDisConnect);
            InitializeComponent();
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
        private async Task DefaultConnect()
        {
            if (SelectCamera == null || IsBusy) return;

            try
            {
                IsBusy = true;
                bool result = await Task.Run(() => SelectCamera.Connect());

                if (result)
                {
                    IsConnected = true;
                }
                else
                {
                    MessageBox.Show("相机连接失败", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{ex.ToString()}", LogSource);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task DefaultDisConnect()
        {
            if (SelectCamera == null || IsBusy) return;

            try
            {
                IsBusy = true;
                bool result = await Task.Run(() => SelectCamera.Disconnect());

                if (result)
                {
                    IsConnected = false;
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{ex.ToString()}", LogSource);
            }
            finally
            {
                IsBusy = false;
            }
        }
        #endregion

        #region 依赖属性变更回调

        /// <summary>
        /// 连接状态变更时更新按钮可用状态
        /// </summary>
        private static void OnIsConnectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ConnectionView control)
            {
                bool isConnected = (bool)e.NewValue;

                // 更新按钮可用状态
                control.IsConnectEnabled = !isConnected;
                control.IsDisconnectEnabled = isConnected;

                // 触发路由事件
                var args = new RoutedPropertyChangedEventArgs<bool>(
                    (bool)e.OldValue,
                    isConnected,
                    ConnectionStateChangedEvent);
                control.RaiseEvent(args);

                var command = control.ConnectStateCommand;
                if (command == null) return;

                if (command.CanExecute(args))
                { 
                    command.Execute(args);
                }
            }
        }

        #endregion
    }
}
