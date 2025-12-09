using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace JZNB.AOI.Controls.Views.Camera
{
    /// <summary>
    /// 模板操作模块 - 提供模板保存和加载功能
    /// </summary>
    public partial class TemplateView : UserControl
    {
        #region 依赖属性 - 命令

        /// <summary>
        /// 保存模板命令
        /// </summary>
        public static readonly DependencyProperty SaveTemplateCommandProperty =
            DependencyProperty.Register(
                nameof(SaveTemplateCommand),
                typeof(ICommand),
                typeof(TemplateView),
                new PropertyMetadata(null));

        public ICommand? SaveTemplateCommand
        {
            get => (ICommand?)GetValue(SaveTemplateCommandProperty);
            set => SetValue(SaveTemplateCommandProperty, value);
        }

        /// <summary>
        /// 加载模板命令
        /// </summary>
        public static readonly DependencyProperty LoadTemplateCommandProperty =
            DependencyProperty.Register(
                nameof(LoadTemplateCommand),
                typeof(ICommand),
                typeof(TemplateView),
                new PropertyMetadata(null));

        public ICommand? LoadTemplateCommand
        {
            get => (ICommand?)GetValue(LoadTemplateCommandProperty);
            set => SetValue(LoadTemplateCommandProperty, value);
        }

        #endregion

        #region 依赖属性 - 数据

        /// <summary>
        /// 模板保存路径
        /// </summary>
        public static readonly DependencyProperty TemplateSavePathProperty =
            DependencyProperty.Register(
                nameof(TemplateSavePath),
                typeof(string),
                typeof(TemplateView),
                new FrameworkPropertyMetadata(
                    string.Empty,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        public string TemplateSavePath
        {
            get => (string)GetValue(TemplateSavePathProperty);
            set => SetValue(TemplateSavePathProperty, value);
        }

        #endregion

        #region 依赖属性 - 外观

        /// <summary>
        /// 标题
        /// </summary>
        public static readonly DependencyProperty TitleProperty =
            DependencyProperty.Register(
                nameof(Title),
                typeof(string),
                typeof(TemplateView),
                new PropertyMetadata("模板操作"));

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
                typeof(TemplateView),
                new PropertyMetadata(true));

        public bool ShowTitle
        {
            get => (bool)GetValue(ShowTitleProperty);
            set => SetValue(ShowTitleProperty, value);
        }

        /// <summary>
        /// 提示文字
        /// </summary>
        public static readonly DependencyProperty HintTextProperty =
            DependencyProperty.Register(
                nameof(HintText),
                typeof(string),
                typeof(TemplateView),
                new PropertyMetadata("使用显示的ROI区域作为模板区域"));

        public string HintText
        {
            get => (string)GetValue(HintTextProperty);
            set => SetValue(HintTextProperty, value);
        }

        /// <summary>
        /// 保存按钮文字
        /// </summary>
        public static readonly DependencyProperty SaveButtonTextProperty =
            DependencyProperty.Register(
                nameof(SaveButtonText),
                typeof(string),
                typeof(TemplateView),
                new PropertyMetadata("保存模板"));

        public string SaveButtonText
        {
            get => (string)GetValue(SaveButtonTextProperty);
            set => SetValue(SaveButtonTextProperty, value);
        }

        /// <summary>
        /// 加载按钮文字
        /// </summary>
        public static readonly DependencyProperty LoadButtonTextProperty =
            DependencyProperty.Register(
                nameof(LoadButtonText),
                typeof(string),
                typeof(TemplateView),
                new PropertyMetadata("加载模板"));

        public string LoadButtonText
        {
            get => (string)GetValue(LoadButtonTextProperty);
            set => SetValue(LoadButtonTextProperty, value);
        }

        /// <summary>
        /// 是否显示加载按钮
        /// </summary>
        public static readonly DependencyProperty ShowLoadButtonProperty =
            DependencyProperty.Register(
                nameof(ShowLoadButton),
                typeof(bool),
                typeof(TemplateView),
                new PropertyMetadata(false));

        public bool ShowLoadButton
        {
            get => (bool)GetValue(ShowLoadButtonProperty);
            set => SetValue(ShowLoadButtonProperty, value);
        }

        #endregion

        #region 路由事件

        /// <summary>
        /// 模板保存完成事件
        /// </summary>
        public static readonly RoutedEvent TemplateSavedEvent =
            EventManager.RegisterRoutedEvent(
                nameof(TemplateSaved),
                RoutingStrategy.Bubble,
                typeof(RoutedEventHandler),
                typeof(TemplateView));

        public event RoutedEventHandler TemplateSaved
        {
            add => AddHandler(TemplateSavedEvent, value);
            remove => RemoveHandler(TemplateSavedEvent, value);
        }

        /// <summary>
        /// 模板加载完成事件
        /// </summary>
        public static readonly RoutedEvent TemplateLoadedEvent =
            EventManager.RegisterRoutedEvent(
                nameof(TemplateLoaded),
                RoutingStrategy.Bubble,
                typeof(RoutedEventHandler),
                typeof(TemplateView));

        public event RoutedEventHandler TemplateLoaded
        {
            add => AddHandler(TemplateLoadedEvent, value);
            remove => RemoveHandler(TemplateLoadedEvent, value);
        }

        #endregion

        #region 构造函数

        public TemplateView()
        {
            InitializeComponent();
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 触发模板保存完成事件
        /// </summary>
        public void RaiseTemplateSaved()
        {
            RaiseEvent(new RoutedEventArgs(TemplateSavedEvent, this));
        }

        /// <summary>
        /// 触发模板加载完成事件
        /// </summary>
        public void RaiseTemplateLoaded()
        {
            RaiseEvent(new RoutedEventArgs(TemplateLoadedEvent, this));
        }

        /// <summary>
        /// 清除模板路径
        /// </summary>
        public void ClearTemplatePath()
        {
            TemplateSavePath = string.Empty;
        }

        #endregion
    }
}