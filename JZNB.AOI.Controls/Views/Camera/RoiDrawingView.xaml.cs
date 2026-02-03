using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.ROI;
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
        /// ROI管理图层
        /// </summary>
        public ROILayer ROILayers
        {
            get { return (ROILayer)GetValue(ROILayersProperty); }
            set { SetValue(ROILayersProperty, value); }
        }

        public static readonly DependencyProperty ROILayersProperty =
            DependencyProperty.Register(
                nameof(ROILayers),
                typeof(ROILayer),
                typeof(RoiDrawingView),
                new FrameworkPropertyMetadata(new ROILayer(), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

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

        #region 构造函数

        public RoiDrawingView()
        {
            InitializeComponent();
        }
        #endregion

        private void RoiListBoxSelectChanged(object sender, SelectionChangedEventArgs e)
        {
            // 防呆1：排除取消选中、无新选中项的情况（AddedItems为空直接返回）
            if (e.AddedItems.Count == 0) return;

            if (e.AddedItems == e.RemovedItems) return;
            // 防呆2：提取第一个元素，并强转为你的ROI实体类（关键步骤）
            var selectItem = e.AddedItems[0] as RoiItem;
            // 防呆3：排除强转失败的情况（避免空引用异常）
            if (selectItem == null) return;

            ROILayers.AttachROI(selectItem); // 保留你原有逻辑
        }
    }
}