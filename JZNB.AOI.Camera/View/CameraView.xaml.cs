using HalconDotNet;
using JZNB.AOI.Camera.Models;
using JZNB.AOI.Camera.ViewModels;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.NavContainer;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using Cursors = System.Windows.Input.Cursors;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using Point = System.Windows.Point;
using UserControl = System.Windows.Controls.UserControl;

namespace JZNB.AOI.Camera.View
{
    /// <summary>
    /// CameraView.xaml 的交互逻辑
    /// </summary>
    public partial class CameraView : UserControl
    {
        #region 私有字段

        private CameraViewModel? _viewModel;

        // Halcon 窗口
        private HWindow? _hWindow;
        private bool _isWindowInitialized;

        // 图像环形缓冲区
        private readonly ImageRingBuffer _imageBuffer = new(3);

        // 当前显示的图像引用
        private HObject? _currentDisplayImage;
        private readonly object _displayLock = new();

        // 显示区域参数
        private double _imageWidth;
        private double _imageHeight;
        private double _windowRow1;
        private double _windowCol1;
        private double _windowRow2;
        private double _windowCol2;

        // 鼠标拖拽相关字段
        private bool _isPanning;
        private Point _panStartPoint;           // 屏幕坐标起始点
        private double _panStartRow1;
        private double _panStartCol1;
        private double _panStartRow2;
        private double _panStartCol2;

        // 缩放参数
        private const double ZoomFactor = 1.2;
        private const double MinZoom = 0.01;
        private const double MaxZoom = 100;

        // ROI 绘制
        private bool _isDrawingRoi;
        private RoiType _currentRoiType;
        private string _currentDrawColor = "green";  // 当前绘制颜色

        // 渲染定时器
        private DispatcherTimer? _renderTimer;
        private volatile bool _needsRepaint;
        private volatile bool _isFirstImage = true;

        // 性能统计
        private int _displayedFrames;
        private DateTime _lastFpsTime = DateTime.Now;

        // 拖拽渲染节流
        private DateTime _lastPanRenderTime = DateTime.MinValue;
        private const int PanRenderIntervalMs = 16; // 约60fps

        #endregion

        /// <summary>
        /// 日志来源标识符
        /// </summary>
        public string LogSource => "CameraView";

        #region 属性

        /// <summary>
        /// 当前缩放比例
        /// </summary>
        public double CurrentZoom
        {
            get
            {
                if (_imageWidth <= 0 || _windowCol2 <= _windowCol1) return 1.0;
                return _imageWidth / (_windowCol2 - _windowCol1);
            }
        }

        #endregion

        #region 事件

        /// <summary>
        /// 绘制完成事件
        /// </summary>
        public event Action<RoiItem>? RoiDrawCompleted;

        /// <summary>
        /// 绘制取消事件
        /// </summary>
        public event Action? RoiDrawCancelled;

        #endregion

        #region 构造函数

        /// <summary>
        /// 构造函数
        /// </summary>
        public CameraView()
        {
            InitializeComponent();

            DataContextChanged += OnDataContextChanged;
            _viewModel = NavService.Services?.GetRequiredService<CameraViewModel>();
            DataContext = _viewModel;

            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
            SizeChanged += OnSizeChanged;
        }

        #endregion

        #region 生命周期

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            // 初始化 Halcon 窗口
            InitializeHalconWindow();

            // 绑定按钮事件
            BtnFitWindow.Click += (s, args) => FitToWindow();
            BtnZoom1To1.Click += (s, args) => Zoom1To1();

            // 启动渲染定时器 - 60 FPS
            //DispatcherPriority.Render 确保渲染优先级较高
            _renderTimer = new DispatcherTimer(DispatcherPriority.Render)
            {
                Interval = TimeSpan.FromMilliseconds(16) // 16ms ≈ 60 FPS
            };
            _renderTimer.Tick += OnRenderTick;
            _renderTimer.Start();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            Cleanup();
        }

        private void OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (_imageWidth > 0 && e.PreviousSize.Width > 0)
            {
                double centerRow = (_windowRow1 + _windowRow2) / 2;
                double centerCol = (_windowCol1 + _windowCol2) / 2;

                double scaleX = e.NewSize.Width / e.PreviousSize.Width;
                double scaleY = e.NewSize.Height / e.PreviousSize.Height;

                double rowRange = (_windowRow2 - _windowRow1) / scaleY;
                double colRange = (_windowCol2 - _windowCol1) / scaleX;

                _windowRow1 = centerRow - rowRange / 2;
                _windowCol1 = centerCol - colRange / 2;
                _windowRow2 = centerRow + rowRange / 2;
                _windowCol2 = centerCol + colRange / 2;

                _needsRepaint = true;
            }
        }

        #endregion

        #region Halcon 窗口初始化

        private void InitializeHalconWindow()
        {
            if (_isWindowInitialized) return;

            try
            {
                if (HalconWindow == null)
                {
                    LogService.Instance.Debug("HalconWindow 控件为空",LogSource);
                    return;
                }

                _hWindow = HalconWindow.HalconWindow;

                if (_hWindow == null)
                {
                    LogService.Instance.Debug("HWindow 尚未初始化",LogSource);
                    return;
                }

                // 禁用自动刷新
                _hWindow.SetWindowParam("flush", "false");
                _hWindow.SetWindowParam("background_color", "gray");
                _hWindow.SetColor("green");
                _hWindow.SetLineWidth(1);
                _hWindow.SetDraw("margin");

                // 绑定 HSmartWindowControlWPF 的鼠标事件
                HalconWindow.HMouseDown += HalconWindow_HMouseDown;
                HalconWindow.HMouseMove += HalconWindow_HMouseMove;
                HalconWindow.HMouseWheel += HalconWindow_HMouseWheel;

                // 使用 WPF 原生事件处理鼠标释放
                HalconWindow.MouseLeftButtonUp += HalconWindow_MouseLeftButtonUp;
                HalconWindow.MouseRightButtonUp += HalconWindow_MouseRightButtonUp;

                // 添加鼠标离开事件
                HalconWindow.MouseLeave += HalconWindow_MouseLeave;

                // 添加鼠标捕获丢失事件
                HalconWindow.LostMouseCapture += HalconWindow_LostMouseCapture;

                _hWindow.ClearWindow();
                _isWindowInitialized = true;

                LogService.Instance.Debug("Halcon 窗口初始化成功",LogSource);
            }
            catch (Exception ex)
            {
                LogService.Instance.Debug($"初始化 Halcon 窗口失败: {ex.Message}",LogSource);
            }
        }

        private void Cleanup()
        {
            _renderTimer?.Stop();
            _renderTimer = null;

            _imageBuffer.Dispose();

            lock (_displayLock)
            {
                _currentDisplayImage = null;
            }

            if (HalconWindow != null && _isWindowInitialized)
            {
                try
                {
                    HalconWindow.HMouseDown -= HalconWindow_HMouseDown;
                    HalconWindow.HMouseMove -= HalconWindow_HMouseMove;
                    HalconWindow.HMouseWheel -= HalconWindow_HMouseWheel;
                    HalconWindow.MouseLeftButtonUp -= HalconWindow_MouseLeftButtonUp;
                    HalconWindow.MouseRightButtonUp -= HalconWindow_MouseRightButtonUp;
                    HalconWindow.MouseLeave -= HalconWindow_MouseLeave;
                    HalconWindow.LostMouseCapture -= HalconWindow_LostMouseCapture;
                }
                catch { }
            }

            UnsubscribeViewModel();
            _isWindowInitialized = false;
        }

        #endregion

        #region 鼠标事件处理

        /// <summary>
        /// 鼠标按下
        /// </summary>
        private void HalconWindow_HMouseDown(object sender, HSmartWindowControlWPF.HMouseEventArgsWPF e)
        {
            LogService.Instance.Debug($"HMouseDown: Button={e.Button}, Row={e.Row:F1}, Col={e.Column:F1}");

            if (e.Button == MouseButton.Left)
            {
                if (_isDrawingRoi)
                {
                    // ROI绘制模式下不处理拖拽
                    return;
                }
                else
                {
                    // 开始拖拽 - 使用屏幕坐标
                    _isPanning = true;
                    _panStartPoint = Mouse.GetPosition(HalconWindow);
                    _panStartRow1 = _windowRow1;
                    _panStartCol1 = _windowCol1;
                    _panStartRow2 = _windowRow2;
                    _panStartCol2 = _windowCol2;

                    // 捕获鼠标
                    HalconWindow.CaptureMouse();
                    Mouse.OverrideCursor = Cursors.Hand;

                    LogService.Instance.Debug("开始拖拽", LogSource);
                }
            }
            else if (e.Button == MouseButton.Middle)
            {
                FitToWindow();
            }
        }

        /// <summary>
        /// 鼠标左键释放
        /// </summary>
        private void HalconWindow_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            LogService.Instance.Debug($"MouseLeftButtonUp: IsPanning={_isPanning}",LogSource);

            EndPanning();
        }

        /// <summary>
        /// 鼠标右键释放 - 取消拖拽并恢复
        /// </summary>
        private void HalconWindow_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_isPanning)
            {
                // 恢复到拖拽前的状态
                _windowRow1 = _panStartRow1;
                _windowCol1 = _panStartCol1;
                _windowRow2 = _panStartRow2;
                _windowCol2 = _panStartCol2;

                EndPanning();

                LogService.Instance.Debug("取消拖拽，恢复原状态", LogSource);

                _needsRepaint = true;
            }
        }

        /// <summary>
        /// 鼠标离开控件
        /// </summary>
        private void HalconWindow_MouseLeave(object sender, MouseEventArgs e)
        {
            // 鼠标离开时不立即结束拖拽，因为已经捕获了鼠标
            // 只有在没有捕获鼠标的情况下才结束
            if (_isPanning && !HalconWindow.IsMouseCaptured)
            {
                EndPanning();
                    LogService.Instance.Debug("鼠标离开且未捕获，结束拖拽", LogSource);
            }
        }

        /// <summary>
        /// 鼠标捕获丢失
        /// </summary>
        private void HalconWindow_LostMouseCapture(object sender, MouseEventArgs e)
        {
            if (_isPanning)
            {
                EndPanning();
                LogService.Instance.Debug("鼠标捕获丢失，结束拖拽",LogSource);
            }
        }

        /// <summary>
        /// 结束拖拽
        /// </summary>
        private void EndPanning()
        {
            if (!_isPanning) return;

            _isPanning = false;

            // 释放鼠标捕获
            if (HalconWindow.IsMouseCaptured)
            {
                HalconWindow.ReleaseMouseCapture();
            }

            Mouse.OverrideCursor = null;

            LogService.Instance.Debug("结束拖拽", LogSource);

            _needsRepaint = true;
        }

        /// <summary>
        /// 鼠标移动
        /// </summary>
        private void HalconWindow_HMouseMove(object sender, HSmartWindowControlWPF.HMouseEventArgsWPF e)
        {
            // 更新鼠标位置显示（非拖拽时）
            if (!_isPanning)
            {
                UpdateMousePositionDisplay(e.Column, e.Row);
            }

            // 拖拽处理
            if (_isPanning && _hWindow != null)
            {
                // 使用屏幕坐标计算偏移，避免累积误差
                Point currentPoint = Mouse.GetPosition(HalconWindow);
                double deltaX = currentPoint.X - _panStartPoint.X;
                double deltaY = currentPoint.Y - _panStartPoint.Y;

                // 计算图像坐标系中的偏移量
                double windowWidth = HalconWindow.ActualWidth;
                double windowHeight = HalconWindow.ActualHeight;

                if (windowWidth <= 0 || windowHeight <= 0) return;

                double imageRangeCol = _panStartCol2 - _panStartCol1;
                double imageRangeRow = _panStartRow2 - _panStartRow1;

                double deltaCol = -deltaX * imageRangeCol / windowWidth;
                double deltaRow = -deltaY * imageRangeRow / windowHeight;

                // 更新窗口位置
                _windowRow1 = _panStartRow1 + deltaRow;
                _windowCol1 = _panStartCol1 + deltaCol;
                _windowRow2 = _panStartRow2 + deltaRow;
                _windowCol2 = _panStartCol2 + deltaCol;

                // 更新鼠标位置显示
                TxtMouseInfo.Text = $"X: {e.Column:F0}  Y: {e.Row:F0}  (拖拽中)";

                // 节流渲染，避免过于频繁
                var now = DateTime.Now;
                if ((now - _lastPanRenderTime).TotalMilliseconds >= PanRenderIntervalMs)
                {
                    _lastPanRenderTime = now;
                    RenderForPanning();
                }
            }
        }

        /// <summary>
        /// 鼠标滚轮 - 缩放
        /// </summary>
        private void HalconWindow_HMouseWheel(object sender, HSmartWindowControlWPF.HMouseEventArgsWPF e)
        {
            if (_hWindow == null || _imageWidth <= 0) return;

            try
            {
                double mouseRow = e.Row;
                double mouseCol = e.Column;
                double zoomDelta = e.Delta > 0 ? 1.0 / ZoomFactor : ZoomFactor;

                double currentScale = (_windowCol2 - _windowCol1) / _imageWidth;
                double newScale = currentScale * zoomDelta;

                if (newScale < MinZoom || newScale > MaxZoom) return;

                double rowRange = _windowRow2 - _windowRow1;
                double colRange = _windowCol2 - _windowCol1;

                double mouseRowRatio = (mouseRow - _windowRow1) / rowRange;
                double mouseColRatio = (mouseCol - _windowCol1) / colRange;

                double newRowRange = rowRange * zoomDelta;
                double newColRange = colRange * zoomDelta;

                _windowRow1 = mouseRow - mouseRowRatio * newRowRange;
                _windowCol1 = mouseCol - mouseColRatio * newColRange;
                _windowRow2 = _windowRow1 + newRowRange;
                _windowCol2 = _windowCol1 + newColRange;

                RenderFrameImmediate();
            }
            catch (Exception ex)
            {
                LogService.Instance.Debug($"滚轮缩放失败: {ex.Message}", LogSource);
            }
        }

        /// <summary>
        /// 拖拽时的简化渲染 - 优化防闪烁
        /// </summary>
        private void RenderForPanning()
        {
            if (_hWindow == null) return;

            // 使用非阻塞方式尝试获取锁
            if (!System.Threading.Monitor.TryEnter(_displayLock, 0))
                return;

            try
            {
                // 先设置显示区域
                _hWindow.SetPart(_windowRow1, _windowCol1, _windowRow2, _windowCol2);

                // 清除窗口
                _hWindow.ClearWindow();

                // 显示图像
                if (_currentDisplayImage != null)
                {
                    _hWindow.DispObj(_currentDisplayImage);
                }

                // 渲染ROI
                RenderVisibleRoisInternal();

                // 一次性刷新到屏幕
                _hWindow.FlushBuffer();

                // 更新缩放信息
                TxtZoomInfo.Text = $"{CurrentZoom * 100:F0}%";
            }
            catch (Exception ex)
            {
                LogService.Instance.Debug($"拖拽渲染失败: {ex.Message}", LogSource);
            }
            finally
            {
                System.Threading.Monitor.Exit(_displayLock);
            }
        }

        /// <summary>
        /// 立即渲染完整帧
        /// </summary>
        private void RenderFrameImmediate()
        {
            if (_hWindow == null) return;

            lock (_displayLock)
            {
                try
                {
                    _hWindow.SetPart(_windowRow1, _windowCol1, _windowRow2, _windowCol2);
                    _hWindow.ClearWindow();

                    if (_currentDisplayImage != null)
                    {
                        _hWindow.DispObj(_currentDisplayImage);
                    }

                    RenderVisibleRoisInternal();
                    _hWindow.FlushBuffer();
                    TxtZoomInfo.Text = $"{CurrentZoom * 100:F0}%";
                }
                catch (Exception ex)
                {
                        LogService.Instance.Debug($"即时渲染失败: {ex.Message}", LogSource);
                }
            }
        }

        /// <summary>
        /// 更新鼠标位置显示
        /// </summary>
        private void UpdateMousePositionDisplay(double col, double row)
        {
            bool inRange = col >= 0 && row >= 0 && col < _imageWidth && row < _imageHeight;

            if (inRange && _currentDisplayImage != null)
            {
                if (System.Threading.Monitor.TryEnter(_displayLock, 0))
                {
                    try
                    {
                        HOperatorSet.GetGrayval(_currentDisplayImage, (int)row, (int)col, out HTuple grayVal);
                        TxtMouseInfo.Text = $"X: {col:F0}  Y: {row:F0}  Gray: {grayVal.I}";
                    }
                    catch
                    {
                        TxtMouseInfo.Text = $"X: {col:F0}  Y: {row:F0}  Gray: -";
                    }
                    finally
                    {
                        System.Threading.Monitor.Exit(_displayLock);
                    }
                }
            }
            else
            {
                TxtMouseInfo.Text = $"X: {col:F0}  Y: {row:F0}  Gray: -";
            }
        }

        #endregion

        #region 渲染定时器

        /// <summary>
        /// 渲染定时器回调 - 每16ms执行一次
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void OnRenderTick(object? sender, EventArgs e)
        {
            if (!_isWindowInitialized || _hWindow == null) return;

            // 如果正在拖拽，跳过定时器渲染
            // 拖拽时由鼠标事件直接渲染，避免冲突
            if (_isPanning) return;

            //  尝试从缓冲区读取新图像
            if (_imageBuffer.TryReadLatest(out var newImage) && newImage != null)
            {
                lock (_displayLock)
                {
                    //更新当前显示图像
                    _currentDisplayImage = newImage;

                    try
                    {
                        // 获取图像尺寸
                        HOperatorSet.GetImageSize(newImage, out HTuple w, out HTuple h);
                        _imageWidth = w.D;
                        _imageHeight = h.D;
                    }
                    catch { }

                    //如果是第一张图像，自动适应窗口
                    if (_isFirstImage)
                    {
                        _isFirstImage = false;
                        FitToWindowInternal();
                    }
                }
                // 标记需要重绘
                _needsRepaint = true;
            }

            if (_needsRepaint)
            {
                _needsRepaint = false;
                RenderFrame();
            }
        }

        /// <summary>
        /// 渲染一帧 - 这是FlushBuffer机制的核心！
        /// </summary>
        private void RenderFrame()
        {
            if (_hWindow == null) return;

            lock (_displayLock)
            {
                try
                {
                    //设置显示区域
                    _hWindow.SetPart(_windowRow1, _windowCol1, _windowRow2, _windowCol2);
                    //清除后台缓冲区
                    _hWindow.ClearWindow();

                    if (_currentDisplayImage != null)
                    {
                        // DispObj 将图像绘制到后台缓冲区
                        // 由于 flush="false"，屏幕上看不到任何变化
                        _hWindow.DispObj(_currentDisplayImage);
                    }

                    //绘制所有可见的ROI到后台缓冲区
                    RenderVisibleRoisInternal();

                    //FlushBuffer - 一次性刷新到屏幕！
                    // 将后台缓冲区的所有内容一次性复制到前台缓冲区
                    // 用户看到的是完整的一帧，没有任何闪烁
                    _hWindow.FlushBuffer();

                    // 更新统计信息
                    _displayedFrames++;
                    UpdateDisplayInfo();
                }
                catch (Exception ex)
                {
                        LogService.Instance.Debug($"渲染失败: {ex.Message}", LogSource);
                }
            }
        }

        private void UpdateDisplayInfo()
        {
            var now = DateTime.Now;
            if ((now - _lastFpsTime).TotalSeconds >= 1)
            {
                double displayFps = _displayedFrames / (now - _lastFpsTime).TotalSeconds;
                TxtZoomInfo.Text = $"{CurrentZoom * 100:F0}% | {displayFps:F0} DPS";
                _displayedFrames = 0;
                _lastFpsTime = now;
            }
        }

        #endregion

        #region 图像设置接口

        /// <summary>
        /// 设置要显示的图像
        /// </summary>
        public void SetImage(HObject? image)
        {
            if (image == null) return;
            //将图像写入环形缓冲区
            _imageBuffer.Write(image);
        }

        #endregion

        #region 显示控制

        /// <summary>
        /// 自适应窗口
        /// </summary>
        public void FitToWindow()
        {
            FitToWindowInternal();
            _needsRepaint = true;
        }

        /// <summary>
        /// 自适应窗口
        /// </summary>
        private void FitToWindowInternal()
        {
            if (_hWindow == null || _imageWidth <= 0 || _imageHeight <= 0) return;

            //Halcon 窗口控件的实际显示宽
            double windowWidth = HalconWindow.ActualWidth > 0 ? HalconWindow.ActualWidth : 640;
            //Halcon 窗口控件的实际显示高
            double windowHeight = HalconWindow.ActualHeight > 0 ? HalconWindow.ActualHeight : 480;

            // 水平方向缩放比例
            double scaleX = windowWidth / _imageWidth;
            // 垂直方向缩放比例
            double scaleY = windowHeight / _imageHeight;
            // 最终缩放比例（取较小值）
            //这是 "等比例缩放" 的核心逻辑，避免图像拉伸变形：
            //① 水平缩放比例 scaleX：窗口水平宽度 ÷ 图像水平宽度 → 表示 "图像要放大 / 缩小多少倍才能填满窗口水平方向"；
            //② 垂直缩放比例 scaleY：窗口垂直高度 ÷ 图像垂直高度 → 表示 "图像要放大 / 缩小多少倍才能填满窗口垂直方向"；
            //③ 最终缩放比例 scale：取 scaleX 和 scaleY 中的较小值 → 确保图像缩放后，水平和垂直方向都能完全显示在窗口内，不会超出边界；
            double scale = Math.Min(scaleX, scaleY);

            // 缩放后图像的水平显示宽度
            double displayWidth = _imageWidth * scale;
            // 缩放后图像的垂直显示高度
            double displayHeight = _imageHeight * scale;

            // 水平居中偏移量
            //窗口水平宽度 - 缩放后图像宽度 → 得到水平方向的 "剩余空间"（两边空白区域总和）
            double offsetX = (windowWidth - displayWidth) / 2 / scale;
            // 垂直居中偏移量
            double offsetY = (windowHeight - displayHeight) / 2 / scale;

            // 窗口显示区域的顶部行坐标
            _windowRow1 = -offsetY;

            // 窗口显示区域的左侧列坐标
            _windowCol1 = -offsetX;

            // 窗口显示区域的底部行坐标
            _windowRow2 = _imageHeight + offsetY;

            // 窗口显示区域的右侧列坐标
            _windowCol2 = _imageWidth + offsetX;
        }

        /// <summary>
        /// 1:1显示
        /// </summary>
        public void Zoom1To1()
        {
            if (_imageWidth <= 0 || _imageHeight <= 0) return;

            //获取 Halcon 控件的实际显示宽高
            double windowWidth = HalconWindow.ActualWidth > 0 ? HalconWindow.ActualWidth : 640;
            double windowHeight = HalconWindow.ActualHeight > 0 ? HalconWindow.ActualHeight : 480;

            // 图像垂直方向中心点（行坐标）
            double centerRow = _imageHeight / 2;
            // 图像水平方向中心点（列坐标）
            double centerCol = _imageWidth / 2;

            // 显示区域顶部行坐标
            _windowRow1 = centerRow - windowHeight / 2;
            // 显示区域左侧列坐标
            _windowCol1 = centerCol - windowWidth / 2;
            // 显示区域底部行坐标
            _windowRow2 = centerRow + windowHeight / 2;
            // 显示区域右侧列坐标
            _windowCol2 = centerCol + windowWidth / 2;

            _needsRepaint = true;
        }

        /// <summary>
        /// 清除窗口
        /// </summary>
        public void ClearWindow()
        {
            if (_hWindow == null) return;
            try
            {
                _hWindow.ClearWindow();
                _hWindow.SetPart(0, 0, -1, -1);
                _hWindow.FlushBuffer();
            }
            catch { }
        }

        /// <summary>
        /// 强制重绘
        /// </summary>
        public void ForceRepaint()
        {
            _needsRepaint = true;
        }

        #endregion

        #region ROI 绘制

        /// <summary>
        /// 开始绘制ROI（带颜色参数）
        /// </summary>
        public void StartDrawRoi(RoiType roiType, string color)
        {
            if (_hWindow == null || _currentDisplayImage == null)
            {
                LogService.Instance.Debug("无法绘制ROI：窗口或图像未初始化",LogSource);
                _viewModel?.CancelRoiDrawing();
                return;
            }

            _isDrawingRoi = true;
            _currentRoiType = roiType;
            _currentDrawColor = color ?? "green";
            Mouse.OverrideCursor = Cursors.Cross;

            // 暂停渲染定时器，避免与Halcon绑制冲突
            _renderTimer?.Stop();

            // 在后台线程执行绘制，避免阻塞UI
            Task.Run(() =>
            {
                RoiItem? roiItem = null;

                try
                {
                    roiItem = ExecuteDrawRoi(roiType);
                }
                catch (HOperatorException hex)
                {
                    // 用户按ESC取消绘制
                    LogService.Instance.Debug($"ROI绘制被取消: {hex.Message}", LogSource);
                }
                catch (Exception ex)
                {
                    LogService.Instance.Debug($"绘制ROI失败: {ex.Message}", LogSource);
                }

                // 回到UI线程处理结果
                Dispatcher.Invoke(() =>
                {
                    // 恢复渲染定时器
                    _renderTimer?.Start();

                    _isDrawingRoi = false;
                    _currentRoiType = RoiType.None;
                    Mouse.OverrideCursor = null;

                    // 确保flush模式恢复为false
                    if (_hWindow != null)
                    {
                        try
                        {
                            _hWindow.SetWindowParam("flush", "false");
                        }
                        catch { }
                    }

                    if (roiItem != null)
                    {
                        _viewModel?.AddRoi(roiItem);
                        RoiDrawCompleted?.Invoke(roiItem);
                    }
                    else
                    {
                        _viewModel?.CancelRoiDrawing();
                        RoiDrawCancelled?.Invoke();
                    }

                    // 绘制完成后强制重绘一帧
                    _needsRepaint = true;
                });
            });
        }

        /// <summary>
        /// 执行具体的ROI绘制操作
        /// </summary>
        private RoiItem? ExecuteDrawRoi(RoiType roiType)
        {
            if (_hWindow == null) return null;

            // 在绘制前先渲染当前帧作为背景 
            // 这样Halcon的交互式绘制会在这个背景上进行
            Dispatcher.Invoke(() =>
            {
                lock (_displayLock)
                {
                    try
                    {
                        // 先设置显示区域
                        _hWindow.SetPart(_windowRow1, _windowCol1, _windowRow2, _windowCol2);

                        // 清除并显示当前图像
                        _hWindow.ClearWindow();
                        if (_currentDisplayImage != null)
                        {
                            _hWindow.DispObj(_currentDisplayImage);
                        }

                        // 显示已有的ROI
                        RenderVisibleRoisInternal();

                        // 刷新到屏幕
                        _hWindow.FlushBuffer();
                    }
                    catch (Exception ex)
                    {
                        LogService.Instance.Debug($"绘制前渲染失败: {ex.Message}",LogSource);
                    }
                }
            });

            // 使用 "true" 模式但配合预渲染的背景
            // Halcon的Draw系列函数需要flush=true才能看到交互效果
            _hWindow.SetWindowParam("flush", "true");
            _hWindow.SetColor(_currentDrawColor);
            _hWindow.SetLineWidth(2);
            _hWindow.SetDraw("margin");

            try
            {
                return roiType switch
                {
                    RoiType.Rectangle => DrawRectangleRoi(),
                    RoiType.RotatedRectangle => DrawRotatedRectangleRoi(),
                    RoiType.Circle => DrawCircleRoi(),
                    RoiType.Ellipse => DrawEllipseRoi(),
                    RoiType.Polygon => DrawPolygonRoi(),
                    RoiType.FreeRegion => DrawFreeRegionRoi(),
                    _ => null
                };
            }
            finally
            {
                // ★★★ 关键修改：确保在finally中恢复flush模式 ★★★
                try
                {
                    _hWindow.SetWindowParam("flush", "false");
                }
                catch { }
            }
        }

        /// <summary>
        /// 绘制矩形ROI
        /// </summary>
        private RoiItem DrawRectangleRoi()
        {
            _hWindow!.DrawRectangle1(out double row1, out double col1, out double row2, out double col2);

            HOperatorSet.GenRectangle1(out HObject region, row1, col1, row2, col2);

            return new RoiItem
            {
                Roitype = RoiType.Rectangle,
                Row1 = row1,
                Col1 = col1,
                Row2 = row2,
                Col2 = col2,
                Region = region,
                Color = _currentDrawColor
            };
        }

        /// <summary>
        /// 绘制旋转矩形ROI
        /// </summary>
        private RoiItem DrawRotatedRectangleRoi()
        {
            _hWindow!.DrawRectangle2(out double row, out double col, out double phi, out double length1, out double length2);

            HOperatorSet.GenRectangle2(out HObject region, row, col, phi, length1, length2);

            return new RoiItem
            {
                Roitype = RoiType.RotatedRectangle,
                Row = row,
                Col = col,
                Phi = phi,
                Length1 = length1,
                Length2 = length2,
                Region = region,
                Color = _currentDrawColor
            };
        }

        /// <summary>
        /// 绘制圆形ROI
        /// </summary>
        private RoiItem DrawCircleRoi()
        {
            _hWindow!.DrawCircle(out double row, out double col, out double radius);

            HOperatorSet.GenCircle(out HObject region, row, col, radius);

            return new RoiItem
            {
                Roitype = RoiType.Circle,
                Row = row,
                Col = col,
                Radius = radius,
                Region = region,
                Color = _currentDrawColor
            };
        }

        /// <summary>
        /// 绘制椭圆ROI
        /// </summary>
        private RoiItem DrawEllipseRoi()
        {
            _hWindow!.DrawEllipse(out double row, out double col, out double phi, out double radius1, out double radius2);

            HOperatorSet.GenEllipse(out HObject region, row, col, phi, radius1, radius2);

            return new RoiItem
            {
                Roitype = RoiType.Ellipse,
                Row = row,
                Col = col,
                Phi = phi,
                Radius1 = radius1,
                Radius2 = radius2,
                Region = region,
                Color = _currentDrawColor
            };
        }

        /// <summary>
        /// 绘制多边形ROI
        /// </summary>
        private RoiItem DrawPolygonRoi()
        {
            // 使用DrawXld绘制多边形轮廓
            HXLDCont xldContour = _hWindow!.DrawXld("true", "true", "true", "true");

            HOperatorSet.GetContourXld(xldContour, out HTuple rows, out HTuple cols);
            HOperatorSet.GenRegionContourXld(xldContour, out HObject region, "filled");

            xldContour.Dispose();

            return new RoiItem
            {
                Roitype = RoiType.Polygon,
                Rows = rows.ToDArr(),
                Cols = cols.ToDArr(),
                Region = region,
                Color = _currentDrawColor
            };
        }

        /// <summary>
        /// 绘制自由区域ROI
        /// </summary>
        private RoiItem DrawFreeRegionRoi()
        {
            HRegion freeRegion = _hWindow!.DrawRegion();

            return new RoiItem
            {
                Roitype = RoiType.FreeRegion,
                Region = freeRegion,
                Color = _currentDrawColor
            };
        }

        /// <summary>
        /// 取消绘制ROI
        /// </summary>
        public void CancelDrawRoi()
        {
            _isDrawingRoi = false;
            _currentRoiType = RoiType.None;
            Mouse.OverrideCursor = null;

            // 确保渲染定时器恢复运行
            if (_renderTimer != null && !_renderTimer.IsEnabled)
            {
                _renderTimer.Start();
            }

            // 确保flush模式恢复
            if (_hWindow != null)
            {
                try
                {
                    _hWindow.SetWindowParam("flush", "false");
                }
                catch { }
            }

            _needsRepaint = true;
        }


        #endregion

        #region ROI 显示

        /// <summary>
        /// 渲染所有可见的ROI（内部方法，在锁内调用）
        /// </summary>
        private void RenderVisibleRoisInternal()
        {
            if (_viewModel == null || _hWindow == null) return;

            foreach (var roi in _viewModel.RoiList)
            {
                if (!roi.IsVisible || roi.Region == null) continue;

                try
                {
                    // 使用ROI自身的颜色
                    string color = roi.Color ?? "green";
                    // 区分选中和未选中的线宽
                    int lineWidth = roi.IsSelected ? 3 : roi.LineWidth;

                    // 设置绘制属性
                    _hWindow.SetColor(color);
                    // 设置线宽
                    _hWindow.SetLineWidth(lineWidth);
                    // 只绘制轮廓，不填充
                    _hWindow.SetDraw("margin");
                    // 绘制ROI区域
                    _hWindow.DispObj(roi.Region);

                    // 如果选中，显示名称标签
                    if (roi.IsSelected)
                    {
                        DisplayRoiLabelInternal(roi);
                    }
                }
                catch (Exception ex)
                {
                    LogService.Instance.Debug($"渲染ROI {roi.Name} 失败: {ex.Message}", LogSource);
                }
            }
        }

        /// <summary>
        /// 渲染所有可见的ROI（公开方法，带锁）
        /// </summary>
        private void RenderVisibleRois()
        {
            lock (_displayLock)
            {
                RenderVisibleRoisInternal();
            }
        }

        /// <summary>
        /// 显示ROI名称标签（内部方法）
        /// </summary>
        private void DisplayRoiLabelInternal(RoiItem roi)
        {
            if (_hWindow == null) return;

            try
            {
                _hWindow.SetColor("white");

                // 在ROI中心上方显示名称
                double labelRow = roi.CenterRow - 20;
                double labelCol = roi.CenterCol;

                // 确保标签在可视范围内
                if (labelRow < _windowRow1) labelRow = roi.CenterRow + 20;

                // 设置位置
                _hWindow.SetTposition((int)labelRow, (int)labelCol);
                // 写入文字
                _hWindow.WriteString(roi.Name);
            }
            catch (Exception ex)
            {
                LogService.Instance.Debug($"显示ROI标签失败: {ex.Message}", LogSource);
            }
        }

        /// <summary>
        /// 显示指定的ROI（高亮）
        /// </summary>
        public void DisplaySelectRoi(RoiItem roi)
        {
            if (roi == null || roi.Region == null || _hWindow == null) return;

            try
            {
                lock (_displayLock)
                {
                    string color = roi.Color ?? "green";
                    _hWindow.SetColor(color);
                    _hWindow.SetLineWidth(3);
                    _hWindow.SetDraw("margin");
                    _hWindow.DispObj(roi.Region);
                    DisplayRoiLabelInternal(roi);
                    _hWindow.FlushBuffer();
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"显示选中ROI失败: {ex.Message}", LogSource);
            }
        }

        /// <summary>
        /// 显示所有可见的ROI
        /// </summary>
        public void DisplayAllRoi()
        {
            _needsRepaint = true;
        }

        /// <summary>
        /// 刷新ROI显示
        /// </summary>
        public void RefreshRoiDisplay()
        {
            _needsRepaint = true;
        }

        /// <summary>
        /// 清除ROI显示（不删除数据，只是不显示）
        /// </summary>
        public void ClearRoiDisplay()
        {
            _needsRepaint = true;
        }

        #endregion

        #region 图像保存

        /// <summary>
        /// 保存图像到文件
        /// </summary>
        public bool SaveImage(string filePath)
        {
            lock (_displayLock)
            {
                if (_currentDisplayImage == null) return false;

                try
                {
                    string ext = System.IO.Path.GetExtension(filePath).ToLower();
                    string format = ext switch
                    {
                        ".png" => "png",
                        ".jpg" or ".jpeg" => "jpeg",
                        ".tiff" or ".tif" => "tiff",
                        _ => "bmp"
                    };

                    HOperatorSet.WriteImage(_currentDisplayImage, format, 0, filePath);
                    return true;
                }
                catch (Exception ex)
                {
                    LogService.Instance.Debug($"保存图像失败: {ex.Message}", LogSource);
                    return false;
                }
            }
        }

        #endregion

        #region ViewModel 事件订阅

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.OldValue is CameraViewModel oldVm)
                UnsubscribeFromViewModel(oldVm);

            if (e.NewValue is CameraViewModel newVm)
            {
                SubscribeToViewModel(newVm);
                _viewModel = newVm;
            }
        }

        private void SubscribeToViewModel(CameraViewModel vm)
        {
            // 图像和窗口事件
            vm.OnImageUpdated += OnImageUpdated;
            vm.OnFitWindowRequested += OnFitWindowRequested;
            vm.OnSaveImageRequested += OnSaveImageRequested;

            // ROI 事件（注意：现在有两个参数）
            vm.OnDrawRoiRequested += OnDrawRoiRequested;
            vm.OnCancelDrawRoiRequested += OnCancelDrawRoiRequested;
            vm.OnShowSelectRoiRequested += OnShowSelectRoiRequested;
            vm.OnShowAllRoiRequested += OnShowAllRoiRequested;
            vm.OnHideSelectRoiRequested += OnHideSelectRoiRequested;
            vm.OnHideAllRoiRequested += OnHideAllRoiRequested;
            vm.OnClearAllRoiRequested += OnClearAllRoiRequested;
            vm.OnRefreshRoiDisplayRequested += OnRefreshRoiDisplayRequested;
        }

        private void UnsubscribeFromViewModel(CameraViewModel vm)
        {
            // 图像和窗口事件
            vm.OnImageUpdated -= OnImageUpdated;
            vm.OnFitWindowRequested -= OnFitWindowRequested;
            vm.OnSaveImageRequested -= OnSaveImageRequested;

            // ROI 事件
            vm.OnDrawRoiRequested -= OnDrawRoiRequested;
            vm.OnCancelDrawRoiRequested -= OnCancelDrawRoiRequested;
            vm.OnShowSelectRoiRequested -= OnShowSelectRoiRequested;
            vm.OnShowAllRoiRequested -= OnShowAllRoiRequested;
            vm.OnHideSelectRoiRequested -= OnHideSelectRoiRequested;
            vm.OnHideAllRoiRequested -= OnHideAllRoiRequested;
            vm.OnClearAllRoiRequested -= OnClearAllRoiRequested;
            vm.OnRefreshRoiDisplayRequested -= OnRefreshRoiDisplayRequested;
        }

        private void UnsubscribeViewModel()
        {
            if (_viewModel != null)
            {
                UnsubscribeFromViewModel(_viewModel);
                _viewModel = null;
            }
        }

        #endregion

        #region ViewModel 事件处理方法

        /// <summary>
        /// 颜色选择器颜色改变事件处理
        /// </summary>
        private void RoiColorPicker_ColorChanged(object? sender, string colorName)
        {
            // 更新ViewModel的当前绘制颜色
            if (_viewModel != null)
            {
                _viewModel.CurrentDrawColor = colorName;
            }

            // 同时更新本地的绘制颜色
            _currentDrawColor = colorName;

            // 刷新ROI显示
            RefreshRoiDisplay();
        }

        private void OnImageUpdated(HObject image)
        {
            if (image == null) return;

            //Dispatcher.CheckAccess() → 检查当前调用这个方法的线程，是否是 Dispatcher 所在的 UI 线程
            if (!Dispatcher.CheckAccess())
            {
                // 不是则 跨线程调度：将本方法委托投递给 UI 线程  需要在UI线程上执行SetImage
                Dispatcher.BeginInvoke(new Action(() => OnImageUpdated(image)));
                return;
            }

            //更新图像到 UI
            SetImage(image);
        }

        /// <summary>
        /// 
        /// </summary>
        private void OnFitWindowRequested()
        {
            Dispatcher.BeginInvoke(FitToWindow);
        }

        private bool OnSaveImageRequested(string filePath)
        {
            return SaveImage(filePath);
        }

        /// <summary>
        /// 挂接请求绘制ROI事件方法（带颜色参数）
        /// </summary>
        /// <param name="roiType">ROI类型</param>
        /// <param name="color">绘制颜色</param>
        private void OnDrawRoiRequested(RoiType roiType, string color)
        {
            Dispatcher.BeginInvoke(() => StartDrawRoi(roiType, color));
        }

        private void OnCancelDrawRoiRequested()
        {
            Dispatcher.BeginInvoke(CancelDrawRoi);
        }

        private void OnShowSelectRoiRequested(RoiItem roi)
        {
            Dispatcher.BeginInvoke(() =>
            {
                if (roi != null)
                {
                    roi.IsVisible = true;
                    RefreshRoiDisplay();
                }
            });
        }

        private void OnShowAllRoiRequested()
        {
            Dispatcher.BeginInvoke(DisplayAllRoi);
        }

        private void OnHideSelectRoiRequested(RoiItem roi)
        {
            Dispatcher.BeginInvoke(() =>
            {
                if (roi != null)
                {
                    roi.IsVisible = false;
                    RefreshRoiDisplay();
                }
            });
        }

        private void OnHideAllRoiRequested()
        {
            Dispatcher.BeginInvoke(RefreshRoiDisplay);
        }

        private void OnClearAllRoiRequested()
        {
            Dispatcher.BeginInvoke(ClearRoiDisplay);
        }

        private void OnRefreshRoiDisplayRequested()
        {
            Dispatcher.BeginInvoke(RefreshRoiDisplay);
        }

        #endregion
    }

    #region 图像环形缓冲区

    /// <summary>
    /// 图像环形缓冲区 - 用于高效的图像缓存
    /// 
    /// 为什么需要环形缓冲区？
    /// 1. 解耦生产者（相机）和消费者（渲染）
    /// 2. 避免渲染阻塞采集
    /// 3. 自动丢弃旧帧，始终显示最新图像
    /// </summary>
    public sealed class ImageRingBuffer : IDisposable
    {
        /// <summary>
        /// // 存储图像的核心数组（环形缓冲区本体）
        /// 每个元素存储一帧图像
        /// </summary>
        private readonly HObject?[] _buffer;

        /// <summary>
        /// 缓冲区的容量（最多能存多少帧图像）
        /// </summary>
        private readonly int _capacity;

        /// <summary>
        /// 下一次写入图像的数组索引（标记当前写到哪了）
        /// </summary>
        private volatile int _writeIndex;

        /// <summary>
        /// // 缓冲区是否有新图像（未被消费者读取）
        /// </summary>
        private volatile bool _hasNewImage;

        /// <summary>
        /// 写入操作的互斥锁（保证线程安全）
        /// </summary>
        private readonly object _writeLock = new();

        /// <summary>
        /// 缓冲区是否已被释放（Dispose 已调用）
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// 构造函数
        /// 初始化环形缓冲区的 "基础配置"
        /// </summary>
        /// <param name="capacity">缓冲区容量，默认3帧</param>
        public ImageRingBuffer(int capacity = 3)
        {
            _capacity = capacity;
            _buffer = new HObject?[capacity];
            _writeIndex = 0;
        }

        /// <summary>
        /// 是否有新图像
        /// </summary>
        public bool HasNewImage => _hasNewImage;

        /// <summary>
        /// 写入图像
        /// </summary>
        public void Write(HObject image)
        {
            //无效状态校验
            if (_disposed || image == null) return;

            lock (_writeLock)
            {
                // 计算下一个写入位置（环形核心逻辑）
                //因为是取模  第一次调用Write 写入位置1  第二次 写入位置2  第三次调用写入位置0
                int nextIndex = (_writeIndex + 1) % _capacity;

                //释放该位置的旧图像（避免内存泄漏）
                _buffer[nextIndex]?.Dispose();

                //复制图像到缓冲区（关键：避免原图被外部释放后失效）
                _buffer[nextIndex] = image.CopyObj(1, -1);

                //更新写入位置：下次写入从新位置开始
                _writeIndex = nextIndex;

                //标记有新图像：通知消费者可以读取
                _hasNewImage = true;
            }
        }

        /// <summary>
        /// 读取最新图像
        /// </summary>
        public HObject? ReadLatest()
        {
            if (_disposed) return null;
            _hasNewImage = false;
            //返回 _buffer 数组中 _writeIndex 指向的图像
            return _buffer[_writeIndex];
        }

        /// <summary>
        /// 是否读到新图像
        /// </summary>
        /// <param name="image"></param>
        /// <returns></returns>
        public bool TryReadLatest(out HObject? image)
        {
            image = null;
            if (!_hasNewImage || _disposed) return false;
            //赋值给 out 参数 image，将最新图像传递给调用方
            image = ReadLatest();
            //告知调用方  是否成功读取到有效新图像
            return image != null;
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            lock (_writeLock)
            {
                for (int i = 0; i < _capacity; i++)
                {
                    _buffer[i]?.Dispose();
                    _buffer[i] = null;
                }
            }
        }
    }

    #endregion
}