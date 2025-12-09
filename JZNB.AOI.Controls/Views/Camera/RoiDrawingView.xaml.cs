using JZNB.AOI.Model.Camera;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Configuration;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace JZNB.AOI.Controls.Views.Camera
{
    /// <summary>
    /// ROI绘制模块 - 提供ROI绘制、管理、显示控制功能
    /// </summary>
    public partial class RoiDrawingView : UserControl
    {
        #region 依赖属性 - 数据

        /// <summary>
        /// ROI列表
        /// </summary>
        public static readonly DependencyProperty RoiListProperty =
            DependencyProperty.Register(
                nameof(RoiList),
                typeof(ObservableCollection<RoiItem>),
                typeof(RoiDrawingView),
                new FrameworkPropertyMetadata(
                    null,                                              // 默认值为 null
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault)); // 默认双向绑定


        /// <summary>
        /// ROI列表
        /// </summary>
        public ObservableCollection<RoiItem>? RoiList
        {
            get => (ObservableCollection<RoiItem>?)GetValue(RoiListProperty);
            set => SetValue(RoiListProperty, value);
        }


        /// <summary>
        /// 选中的ROI
        /// </summary>
        public static readonly DependencyProperty SelectedRoiProperty =
            DependencyProperty.Register(
                nameof(SelectedRoi),
                typeof(RoiItem),
                typeof(RoiDrawingView),
                new FrameworkPropertyMetadata(
                    null,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,  // 双向绑定
                    OnSelectedRoiChanged));               // 值变更回调方法

        /// <summary>
        /// 选中的ROI
        /// </summary>
        public RoiItem? SelectedRoi
        {
            get => (RoiItem?)GetValue(SelectedRoiProperty);
            set => SetValue(SelectedRoiProperty, value);
        }


        /// <summary>
        /// 是否正在绘制ROI
        /// </summary>
        public static readonly DependencyProperty IsDrawingRoiProperty =
            DependencyProperty.Register(
                nameof(IsDrawingRoi), 
                typeof(bool), 
                typeof(RoiDrawingView),
                new PropertyMetadata(false));

        public bool IsDrawingRoi
        {
            get { return (bool)GetValue(IsDrawingRoiProperty); }
            set { SetValue(IsDrawingRoiProperty, value); }
        }
        #endregion

        #region 依赖属性 - 绘制命令
        /// <summary>
        /// 绘制矩形命令
        /// </summary>
        public static readonly DependencyProperty DrawRectangleCommandProperty =
            DependencyProperty.Register(
                nameof(DrawRectangleCommand), 
                typeof(ICommand), 
                typeof(RoiDrawingView));

        public ICommand? DrawRectangleCommand
        {
            get => (ICommand?)GetValue(DrawRectangleCommandProperty);
            set => SetValue(DrawRectangleCommandProperty, value);
        }

        /// <summary>
        /// 绘制旋转矩形命令
        /// </summary>
        public static readonly DependencyProperty DrawRotatedRectangleCommandProperty =
            DependencyProperty.Register(nameof(DrawRotatedRectangleCommand), typeof(ICommand), typeof(RoiDrawingView));

        public ICommand? DrawRotatedRectangleCommand
        {
            get => (ICommand?)GetValue(DrawRotatedRectangleCommandProperty);
            set => SetValue(DrawRotatedRectangleCommandProperty, value);
        }

        /// <summary>
        /// 绘制圆形命令
        /// </summary>
        public static readonly DependencyProperty DrawCircleCommandProperty =
            DependencyProperty.Register(nameof(DrawCircleCommand), typeof(ICommand), typeof(RoiDrawingView));

        public ICommand? DrawCircleCommand
        {
            get => (ICommand?)GetValue(DrawCircleCommandProperty);
            set => SetValue(DrawCircleCommandProperty, value);
        }

        /// <summary>
        /// 绘制椭圆命令
        /// </summary>
        public static readonly DependencyProperty DrawEllipseCommandProperty =
            DependencyProperty.Register(nameof(DrawEllipseCommand), typeof(ICommand), typeof(RoiDrawingView));

        public ICommand? DrawEllipseCommand
        {
            get => (ICommand?)GetValue(DrawEllipseCommandProperty);
            set => SetValue(DrawEllipseCommandProperty, value);
        }

        /// <summary>
        /// 绘制多边形命令
        /// </summary>
        public static readonly DependencyProperty DrawPolygonCommandProperty =
            DependencyProperty.Register(nameof(DrawPolygonCommand), typeof(ICommand), typeof(RoiDrawingView));

        public ICommand? DrawPolygonCommand
        {
            get => (ICommand?)GetValue(DrawPolygonCommandProperty);
            set => SetValue(DrawPolygonCommandProperty, value);
        }

        /// <summary>
        /// 绘制自由区域命令
        /// </summary>
        public static readonly DependencyProperty DrawFreeRegionCommandProperty =
            DependencyProperty.Register(nameof(DrawFreeRegionCommand), typeof(ICommand), typeof(RoiDrawingView));

        public ICommand? DrawFreeRegionCommand
        {
            get => (ICommand?)GetValue(DrawFreeRegionCommandProperty);
            set => SetValue(DrawFreeRegionCommandProperty, value);
        }

        #endregion

        #region 依赖属性 - 显示/隐藏命令
        /// <summary>
        /// 显示选中的ROI
        /// </summary>
        public static readonly DependencyProperty ShowSelectedRoiCommandProperty =
            DependencyProperty.Register(nameof(ShowSelectedRoiCommand), typeof(ICommand), typeof(RoiDrawingView));

        /// <summary>
        /// 显示选中的ROI
        /// </summary>
        public ICommand? ShowSelectedRoiCommand
        {
            get => (ICommand?)GetValue(ShowSelectedRoiCommandProperty);
            set => SetValue(ShowSelectedRoiCommandProperty, value);
        }


        /// <summary>
        /// 隐藏选中的ROI  
        /// </summary>
        public static readonly DependencyProperty HideSelectedRoiCommandProperty =
            DependencyProperty.Register(nameof(HideSelectedRoiCommand), typeof(ICommand), typeof(RoiDrawingView));

        /// <summary>
        /// 隐藏选中的ROI  
        /// </summary>
        public ICommand? HideSelectedRoiCommand
        {
            get => (ICommand?)GetValue(HideSelectedRoiCommandProperty);
            set => SetValue(HideSelectedRoiCommandProperty, value);
        }


        /// <summary>
        /// 显示所有ROI
        /// </summary>
        public static readonly DependencyProperty ShowAllRoiCommandProperty =
            DependencyProperty.Register(nameof(ShowAllRoiCommand), typeof(ICommand), typeof(RoiDrawingView));


        /// <summary>
        /// 显示所有ROI
        /// </summary>
        public ICommand? ShowAllRoiCommand
        {
            get => (ICommand?)GetValue(ShowAllRoiCommandProperty);
            set => SetValue(ShowAllRoiCommandProperty, value);
        }


        /// <summary>
        /// 隐藏所有ROI
        /// </summary>
        public static readonly DependencyProperty HideAllRoiCommandProperty =
            DependencyProperty.Register(nameof(HideAllRoiCommand), typeof(ICommand), typeof(RoiDrawingView));


        /// <summary>
        /// 隐藏所有ROI
        /// </summary>
        public ICommand? HideAllRoiCommand
        {
            get => (ICommand?)GetValue(HideAllRoiCommandProperty);
            set => SetValue(HideAllRoiCommandProperty, value);
        }


        /// <summary>
        /// 切换选中ROI的可见性
        /// </summary>
        public static readonly DependencyProperty ToggleSelectedRoiVisibilityCommandProperty =
            DependencyProperty.Register(nameof(ToggleSelectedRoiVisibilityCommand), typeof(ICommand), typeof(RoiDrawingView));

        /// <summary>
        /// 切换选中ROI的可见性
        /// </summary>
        public ICommand? ToggleSelectedRoiVisibilityCommand
        {
            get => (ICommand?)GetValue(ToggleSelectedRoiVisibilityCommandProperty);
            set => SetValue(ToggleSelectedRoiVisibilityCommandProperty, value);
        }

        #endregion

        #region 依赖属性 - 删除命令
        /// <summary>
        /// 删除选中的ROI
        /// </summary>
        public static readonly DependencyProperty DeleteSelectedRoiCommandProperty =
            DependencyProperty.Register(nameof(DeleteSelectedRoiCommand), typeof(ICommand), typeof(RoiDrawingView));

        /// <summary>
        /// 删除选中的ROI
        /// </summary>
        public ICommand? DeleteSelectedRoiCommand
        {
            get => (ICommand?)GetValue(DeleteSelectedRoiCommandProperty);
            set => SetValue(DeleteSelectedRoiCommandProperty, value);
        }


        /// <summary>
        /// 清空所有ROI
        /// </summary>
        public static readonly DependencyProperty ClearAllRoiCommandProperty =
            DependencyProperty.Register(nameof(ClearAllRoiCommand), typeof(ICommand), typeof(RoiDrawingView));

        /// <summary>
        /// 清空所有ROI
        /// </summary>
        public ICommand? ClearAllRoiCommand
        {
            get => (ICommand?)GetValue(ClearAllRoiCommandProperty);
            set => SetValue(ClearAllRoiCommandProperty, value);
        }

        #endregion

        #region 依赖属性 - 其他操作命令
        /// <summary>
        /// 复制选中的ROI
        /// </summary>
        public static readonly DependencyProperty DuplicateSelectedRoiCommandProperty =
            DependencyProperty.Register(nameof(DuplicateSelectedRoiCommand), typeof(ICommand), typeof(RoiDrawingView));

        /// <summary>
        /// 复制选中的ROI
        /// </summary>
        public ICommand? DuplicateSelectedRoiCommand
        {
            get => (ICommand?)GetValue(DuplicateSelectedRoiCommandProperty);
            set => SetValue(DuplicateSelectedRoiCommandProperty, value);
        }


        /// <summary>
        /// 将ROI移到顶层（最前显示）
        /// </summary>
        public static readonly DependencyProperty MoveRoiToTopCommandProperty =
            DependencyProperty.Register(nameof(MoveRoiToTopCommand), typeof(ICommand), typeof(RoiDrawingView));

        /// <summary>
        /// 将ROI移到顶层（最前显示）
        /// </summary>
        public ICommand? MoveRoiToTopCommand
        {
            get => (ICommand?)GetValue(MoveRoiToTopCommandProperty);
            set => SetValue(MoveRoiToTopCommandProperty, value);
        }


        /// <summary>
        /// 将ROI移到底层（最后显示）
        /// </summary>
        public static readonly DependencyProperty MoveRoiToBottomCommandProperty =
            DependencyProperty.Register(nameof(MoveRoiToBottomCommand), typeof(ICommand), typeof(RoiDrawingView));


        /// <summary>
        /// 将ROI移到底层（最后显示）
        /// </summary>
        public ICommand? MoveRoiToBottomCommand
        {
            get => (ICommand?)GetValue(MoveRoiToBottomCommandProperty);
            set => SetValue(MoveRoiToBottomCommandProperty, value);
        }

        #endregion

        #region 依赖属性 - 文件操作命令
        /// <summary>
        ///  保存ROI到文件
        /// </summary>
        public static readonly DependencyProperty SaveRoiCommandProperty =
            DependencyProperty.Register(nameof(SaveRoiCommand), typeof(ICommand), typeof(RoiDrawingView));

        /// <summary>
        /// 保存ROI到文件
        /// </summary>
        public ICommand? SaveRoiCommand
        {
            get => (ICommand?)GetValue(SaveRoiCommandProperty);
            set => SetValue(SaveRoiCommandProperty, value);
        }


        /// <summary>
        /// 从文件加载ROI
        /// </summary>
        public static readonly DependencyProperty LoadRoiCommandProperty =
            DependencyProperty.Register(nameof(LoadRoiCommand), typeof(ICommand), typeof(RoiDrawingView));


        /// <summary>
        /// 从文件加载ROI
        /// </summary>
        public ICommand? LoadRoiCommand
        {
            get => (ICommand?)GetValue(LoadRoiCommandProperty);
            set => SetValue(LoadRoiCommandProperty, value);
        }

        #endregion

        #region 标题

        /// <summary>
        /// 标题 
        /// </summary>
        public static readonly DependencyProperty TitleProperty =
            DependencyProperty.Register(
                nameof(Title),
                typeof(string),
                typeof(RoiDrawingView),
                new PropertyMetadata("ROI绘制")); // 默认标题

        /// <summary>
        /// 标题 
        /// </summary>
        public string Title
        {
            get => (string)GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        /// <summary>
        /// 是否显示标题
        /// </summary>
        public static readonly DependencyProperty ShowTitleProperty =
            DependencyProperty.Register(
                nameof(ShowTitle),
                typeof(bool),
                typeof(RoiDrawingView),
                new PropertyMetadata(true));

        /// <summary>
        /// 是否显示标题
        /// </summary>
        public bool ShowTitle
        {
            get => (bool)GetValue(ShowTitleProperty);
            set => SetValue(ShowTitleProperty, value);
        }

        #endregion

        #region 路由事件
        /// <summary>
        /// 注册选中ROI变更路由事件
        /// </summary>
        public static readonly RoutedEvent SelectedRoiChangedEvent =
            EventManager.RegisterRoutedEvent(
                nameof(SelectedRoiChanged),
                RoutingStrategy.Bubble,
                typeof(RoutedPropertyChangedEventHandler<RoiItem>),
                typeof(RoiDrawingView));

        /// <summary>
        /// 选中ROI变更路由事件包装器
        /// </summary>
        public event RoutedPropertyChangedEventHandler<RoiItem> SelectedRoiChanged
        {
            add => AddHandler(SelectedRoiChangedEvent, value);
            remove => RemoveHandler(SelectedRoiChangedEvent, value);
        }

        #endregion

        #region 构造函数

        public RoiDrawingView()
        {
            InitializeComponent();
            this.Unloaded += RoiDrawingView_Unloaded;
        }

        #endregion

        #region 依赖属性变更回调

        private static void OnSelectedRoiChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is RoiDrawingView control)  // 模式匹配：确认类型并转换
            {
                // 创建路由事件参数
                var args = new RoutedPropertyChangedEventArgs<RoiItem>(
                    e.OldValue as RoiItem,
                    e.NewValue as RoiItem,
                    SelectedRoiChangedEvent);  // 关联的路由事件
                control.RaiseEvent(args);    // 触发路由事件
            }
        }

        #endregion


        #region 公共方法

        /// <summary>
        /// 获取ROI数量
        /// </summary>
        public int GetRoiCount() => RoiList?.Count ?? 0;

        /// <summary>
        /// 获取可见ROI数量
        /// </summary>
        public int GetVisibleRoiCount()
        {
            if (RoiList == null) return 0;
            int count = 0;
            foreach (var roi in RoiList)
            {
                if (roi.IsVisible) count++;
            }
            return count;
        }

        private void RoiDrawingView_Unloaded(object sender, RoutedEventArgs e)
        {
            // 取消Unloaded事件自身的订阅（可选，加速GC）
            this.Unloaded -= RoiDrawingView_Unloaded;
        }
        #endregion
    }
}