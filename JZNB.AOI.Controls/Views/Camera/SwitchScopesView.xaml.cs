using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Model.Turret;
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
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace JZNB.AOI.Controls.Views.Camera
{
    /// <summary>
    /// 镜头切换控件
    /// </summary>
    public partial class SwitchScopesView : UserControl
    {

        #region 镜头有关依赖属性
        /// <summary>
        /// 镜头ComboBox显示集合
        /// </summary>
        public static readonly DependencyProperty LensProperty =
            DependencyProperty.Register(
                nameof(Lens), 
                typeof(ObservableCollection<LensConfig>), 
                typeof(SwitchScopesView), 
                new PropertyMetadata(null));

        /// <summary>
        /// 镜头显示集合
        /// </summary>
        public ObservableCollection<LensConfig> Lens
        {
            get { return (ObservableCollection<LensConfig>)GetValue(LensProperty); }
            set { SetValue(LensProperty, value); }
        }

        /// <summary>
        /// 当前选择镜头
        /// </summary>
        public static readonly DependencyProperty SelectLensProperty =
            DependencyProperty.Register(
                nameof(SelectLens),
                typeof(LensConfig),
                typeof(SwitchScopesView),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnSelectedLensChanged));



        /// <summary>
        /// 当前选择镜头
        /// </summary>
        public LensConfig SelectLens
        {
            get { return (LensConfig)GetValue(SelectLensProperty); }
            set { SetValue(SelectLensProperty, value); }
        }


        /// <summary>
        /// ComboBox宽度
        /// </summary>
        public static readonly DependencyProperty ComboBoxWidthProperty =
            DependencyProperty.Register(
                nameof(ComboBoxWidth),
                typeof(double),
                typeof(SwitchScopesView),
                new PropertyMetadata(180.0));

        public double ComboBoxWidth
        {
            get => (double)GetValue(ComboBoxWidthProperty);
            set => SetValue(ComboBoxWidthProperty, value);
        }

        #endregion

        #region 依赖属性命令
        /// <summary>
        /// 镜头切换 命令  外界可以绑定  绑定后切换会触发命令
        /// </summary>
        public static readonly DependencyProperty LensSelectChangedCommandProperty =
            DependencyProperty.Register(
                nameof(LensSelectChangedCommand), 
                typeof(ICommand), 
                typeof(SwitchScopesView), 
                new PropertyMetadata(null));

        /// <summary>
        /// 镜头切换 命令  外界可以绑定  绑定后切换会触发命令
        /// </summary>
        public ICommand LensSelectChangedCommand
        {
            get { return (ICommand)GetValue(LensSelectChangedCommandProperty); }
            set { SetValue(LensSelectChangedCommandProperty, value); }
        }
        #endregion

        #region 路由事件
        public static readonly RoutedEvent LensSelectionChangedEvent =
    EventManager.RegisterRoutedEvent(
        nameof(LensSelectionChanged),    // 事件名称
        RoutingStrategy.Bubble,                     // 冒泡策略：向上传递
        typeof(RoutedPropertyChangedEventHandler<LensConfig>),   // 处理器类型
        typeof(SwitchScopesView));

        public event RoutedPropertyChangedEventHandler<ICamera> LensSelectionChanged
        {
            add => AddHandler(LensSelectionChangedEvent, value);
            remove => RemoveHandler(LensSelectionChangedEvent, value);
        }
        #endregion


        #region 依赖属性变更回调
        private static void OnSelectedLensChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not SwitchScopesView control) return;

            var oldLens = e.OldValue as LensConfig;
            var newLens = e.NewValue as LensConfig;

            var routedArgs = new RoutedPropertyChangedEventArgs<LensConfig>(
                oldLens,
                newLens,
                LensSelectionChangedEvent);

            var command = control.LensSelectChangedCommand;
            if (command == null) return;
            if (command.CanExecute(routedArgs))
            {
                command.Execute(routedArgs);  // 执行命令，传递完整参数
            }
        }

        #endregion

        public SwitchScopesView()
        {
            InitializeComponent();
        }
    }
}
