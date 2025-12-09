using JZNB.AOI.Globals.Camera.Adapter;
using System.Windows;
using System.Windows.Controls;

namespace JZNB.AOI.Controls.Views.Camera
{
    /// <summary>
    /// 相机信息模块 - 显示相机基本信息和状态
    /// </summary>
    public partial class CameraInfoView : UserControl
    {
        #region 依赖属性 - 相机信息

        /// <summary>
        /// 选中的相机
        /// </summary>
        public static readonly DependencyProperty SelectedCameraProperty =
            DependencyProperty.Register(
                nameof(SelectedCamera),
                typeof(ICamera),                   // 属性类型 单个相机对象
                typeof(CameraInfoView),
                new FrameworkPropertyMetadata(  // 使用Framework元数据（功能更多）
                    null,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        public ICamera? SelectedCamera
        {
            get => (ICamera?)GetValue(SelectedCameraProperty);
            set => SetValue(SelectedCameraProperty, value);
        }


        /// <summary>
        /// 相机名称
        /// </summary>
        public static readonly DependencyProperty CameraNameProperty =
            DependencyProperty.Register(
                nameof(CameraName),
                typeof(string),
                typeof(CameraInfoView),
                new PropertyMetadata("-"));

        public string CameraName
        {
            get => (string)GetValue(CameraNameProperty);
            set => SetValue(CameraNameProperty, value);
        }

        /// <summary>
        /// 相机型号
        /// </summary>
        public static readonly DependencyProperty ModelNameProperty =
            DependencyProperty.Register(
                nameof(ModelName),
                typeof(string),
                typeof(CameraInfoView),
                new PropertyMetadata("-"));

        public string ModelName
        {
            get => (string)GetValue(ModelNameProperty);
            set => SetValue(ModelNameProperty, value);
        }

        /// <summary>
        /// 序列号
        /// </summary>
        public static readonly DependencyProperty SerialNumberProperty =
            DependencyProperty.Register(
                nameof(SerialNumber),
                typeof(string),
                typeof(CameraInfoView),
                new PropertyMetadata("-"));

        public string SerialNumber
        {
            get => (string)GetValue(SerialNumberProperty);
            set => SetValue(SerialNumberProperty, value);
        }

        /// <summary>
        /// 图像宽度
        /// </summary>
        public static readonly DependencyProperty ImageWidthProperty =
            DependencyProperty.Register(
                nameof(ImageWidth),
                typeof(long),
                typeof(CameraInfoView),
                new PropertyMetadata(0L));

        public long ImageWidth
        {
            get => (long)GetValue(ImageWidthProperty);
            set => SetValue(ImageWidthProperty, value);
        }

        /// <summary>
        /// 图像高度
        /// </summary>
        public static readonly DependencyProperty ImageHeightProperty =
            DependencyProperty.Register(
                nameof(ImageHeight),
                typeof(long),
                typeof(CameraInfoView),
                new PropertyMetadata(0L));

        public long ImageHeight
        {
            get => (long)GetValue(ImageHeightProperty);
            set => SetValue(ImageHeightProperty, value);
        }

        /// <summary>
        /// ROI数量
        /// </summary>
        public static readonly DependencyProperty RoiCountProperty =
            DependencyProperty.Register(
                nameof(RoiCount),
                typeof(int),
                typeof(CameraInfoView),
                new PropertyMetadata(0));

        public int RoiCount
        {
            get => (int)GetValue(RoiCountProperty);
            set => SetValue(RoiCountProperty, value);
        }

        /// <summary>
        /// 是否已连接
        /// </summary>
        public static readonly DependencyProperty IsConnectedProperty =
            DependencyProperty.Register(
                nameof(IsConnected),
                typeof(bool),
                typeof(CameraInfoView),
                new PropertyMetadata(false));

        public bool IsConnected
        {
            get => (bool)GetValue(IsConnectedProperty);
            set => SetValue(IsConnectedProperty, value);
        }

        /// <summary>
        /// 帧率
        /// </summary>
        public static readonly DependencyProperty FrameRateProperty =
            DependencyProperty.Register(
                nameof(FrameRate),
                typeof(double),
                typeof(CameraInfoView),
                new PropertyMetadata(0.0));

        public double FrameRate
        {
            get => (double)GetValue(FrameRateProperty);
            set => SetValue(FrameRateProperty, value);
        }

        /// <summary>
        /// 帧计数
        /// </summary>
        public static readonly DependencyProperty FrameCountProperty =
            DependencyProperty.Register(
                nameof(FrameCount),
                typeof(ulong),
                typeof(CameraInfoView),
                new PropertyMetadata(0UL));

        public ulong FrameCount
        {
            get => (ulong)GetValue(FrameCountProperty);
            set => SetValue(FrameCountProperty, value);
        }

        #endregion

        #region 依赖属性 - 外观控制

        /// <summary>
        /// 标题
        /// </summary>
        public static readonly DependencyProperty TitleProperty =
            DependencyProperty.Register(
                nameof(Title),
                typeof(string),
                typeof(CameraInfoView),
                new PropertyMetadata("CameraInfo"));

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
                typeof(CameraInfoView),
                new PropertyMetadata(true));

        public bool ShowTitle
        {
            get => (bool)GetValue(ShowTitleProperty);
            set => SetValue(ShowTitleProperty, value);
        }

        /// <summary>
        /// 标签列宽度
        /// </summary>
        public static readonly DependencyProperty LabelWidthProperty =
            DependencyProperty.Register(
                nameof(LabelWidth),
                typeof(GridLength),
                typeof(CameraInfoView),
                new PropertyMetadata(new GridLength(60)));

        public GridLength LabelWidth
        {
            get => (GridLength)GetValue(LabelWidthProperty);
            set => SetValue(LabelWidthProperty, value);
        }

        /// <summary>
        /// 是否显示ROI数量
        /// </summary>
        public static readonly DependencyProperty ShowRoiCountProperty =
            DependencyProperty.Register(
                nameof(ShowRoiCount),
                typeof(bool),
                typeof(CameraInfoView),
                new PropertyMetadata(true));

        public bool ShowRoiCount
        {
            get => (bool)GetValue(ShowRoiCountProperty);
            set => SetValue(ShowRoiCountProperty, value);
        }

        /// <summary>
        /// 是否显示连接状态
        /// </summary>
        public static readonly DependencyProperty ShowConnectionStatusProperty =
            DependencyProperty.Register(
                nameof(ShowConnectionStatus),
                typeof(bool),
                typeof(CameraInfoView),
                new PropertyMetadata(true));

        public bool ShowConnectionStatus
        {
            get => (bool)GetValue(ShowConnectionStatusProperty);
            set => SetValue(ShowConnectionStatusProperty, value);
        }

        /// <summary>
        /// 是否显示帧率
        /// </summary>
        public static readonly DependencyProperty ShowFrameRateProperty =
            DependencyProperty.Register(
                nameof(ShowFrameRate),
                typeof(bool),
                typeof(CameraInfoView),
                new PropertyMetadata(false));

        public bool ShowFrameRate
        {
            get => (bool)GetValue(ShowFrameRateProperty);
            set => SetValue(ShowFrameRateProperty, value);
        }

        /// <summary>
        /// 是否显示帧计数
        /// </summary>
        public static readonly DependencyProperty ShowFrameCountProperty =
            DependencyProperty.Register(
                nameof(ShowFrameCount),
                typeof(bool),
                typeof(CameraInfoView),
                new PropertyMetadata(false));

        public bool ShowFrameCount
        {
            get => (bool)GetValue(ShowFrameCountProperty);
            set => SetValue(ShowFrameCountProperty, value);
        }

        #endregion

        #region 构造函数

        public CameraInfoView()
        {
            InitializeComponent();
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 获取分辨率字符串
        /// </summary>
        public string GetResolutionString()
        {
            return $"{ImageWidth} × {ImageHeight}";
        }

        /// <summary>
        /// 获取完整信息摘要
        /// </summary>
        public string GetInfoSummary()
        {
            return $"名称: {CameraName}, 型号: {ModelName}, 序列号: {SerialNumber}, 分辨率: {GetResolutionString()}";
        }

        /// <summary>
        /// 清除所有信息
        /// </summary>
        public void ClearInfo()
        {
            CameraName = "-";
            ModelName = "-";
            SerialNumber = "-";
            ImageWidth = 0;
            ImageHeight = 0;
            RoiCount = 0;
            IsConnected = false;
            FrameRate = 0;
            FrameCount = 0;
        }

        #endregion
    }
}