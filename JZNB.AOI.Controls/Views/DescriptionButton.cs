using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;

namespace JZNB.AOI.Controls
{
    /// <summary>
    /// 悬停显示描述的Button控件
    /// </summary>
    public class DescriptionButton : Button
    {
        #region 依赖属性

        /// <summary>
        /// 描述文本依赖属性
        /// </summary>
        public static readonly DependencyProperty DescriptionProperty =
            DependencyProperty.Register("Description", typeof(string), typeof(DescriptionButton),
                new PropertyMetadata(string.Empty));

        /// <summary>
        /// 悬停延迟时间（毫秒）依赖属性
        /// </summary>
        public static readonly DependencyProperty HoverDelayProperty =
            DependencyProperty.Register("HoverDelay", typeof(int), typeof(DescriptionButton),
                new PropertyMetadata(1500));

        /// <summary>
        /// 工具提示位置依赖属性
        /// </summary>
        public static readonly DependencyProperty TooltipPlacementProperty =
            DependencyProperty.Register("TooltipPlacement", typeof(PlacementMode), typeof(DescriptionButton),
                new PropertyMetadata(PlacementMode.Bottom));

        #endregion

        #region 私有字段

        private ToolTip _toolTip;
        private DispatcherTimer _hoverTimer;
        private Point _mousePosition;

        #endregion

        #region 属性

        /// <summary>
        /// 描述文本
        /// </summary>
        public string Description
        {
            get => (string)GetValue(DescriptionProperty);
            set => SetValue(DescriptionProperty, value);
        }

        /// <summary>
        /// 悬停延迟时间（毫秒）
        /// </summary>
        public int HoverDelay
        {
            get => (int)GetValue(HoverDelayProperty);
            set => SetValue(HoverDelayProperty, value);
        }

        /// <summary>
        /// 工具提示位置
        /// </summary>
        public PlacementMode TooltipPlacement
        {
            get => (PlacementMode)GetValue(TooltipPlacementProperty);
            set => SetValue(TooltipPlacementProperty, value);
        }

        #endregion

        #region 构造函数

        public DescriptionButton()
        {
            InitializeHoverTimer();
            InitializeToolTip();

            // 订阅鼠标事件
            MouseEnter += OnMouseEnter;
            MouseLeave += OnMouseLeave;
            MouseMove += OnMouseMove;
        }

        #endregion

        #region 事件处理

        /// <summary>
        /// 鼠标进入控件事件
        /// </summary>
        private void OnMouseEnter(object sender, MouseEventArgs e)
        {
            if (!string.IsNullOrEmpty(Description))
            {
                _mousePosition = e.GetPosition(this);
                StartHoverTimer();
            }
        }

        /// <summary>
        /// 鼠标离开控件事件
        /// </summary>
        private void OnMouseLeave(object sender, MouseEventArgs e)
        {
            StopHoverTimer();
            HideToolTip();
        }

        /// <summary>
        /// 鼠标移动事件
        /// </summary>
        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            // 如果鼠标移动超过一定距离，重新开始计时
            var currentPosition = e.GetPosition(this);
            var distance = Math.Sqrt(Math.Pow(currentPosition.X - _mousePosition.X, 2) +
                                   Math.Pow(currentPosition.Y - _mousePosition.Y, 2));

            if (distance > 5) // 鼠标移动超过5像素
            {
                _mousePosition = currentPosition;
                if (_hoverTimer.IsEnabled)
                {
                    RestartHoverTimer();
                }
            }
        }

        /// <summary>
        /// 悬停计时器触发事件
        /// </summary>
        private void OnHoverTimerTick(object sender, EventArgs e)
        {
            StopHoverTimer();
            ShowToolTip();
        }

        #endregion

        #region 私有方法

        /// <summary>
        /// 初始化悬停计时器
        /// </summary>
        private void InitializeHoverTimer()
        {
            _hoverTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(HoverDelay)
            };
            _hoverTimer.Tick += OnHoverTimerTick;
        }

        /// <summary>
        /// 初始化工具提示
        /// </summary>
        private void InitializeToolTip()
        {
            _toolTip = new ToolTip
            {
                Placement = TooltipPlacement,
                PlacementTarget = this,
                Content = Description
            };

            // 订阅描述属性变化事件
            var descriptor = DependencyPropertyDescriptor.FromProperty(DescriptionProperty, typeof(DescriptionButton));
            descriptor.AddValueChanged(this, OnDescriptionChanged);
        }

        /// <summary>
        /// 开始悬停计时器
        /// </summary>
        private void StartHoverTimer()
        {
            _hoverTimer.Interval = TimeSpan.FromMilliseconds(HoverDelay);
            _hoverTimer.Start();
        }

        /// <summary>
        /// 停止悬停计时器
        /// </summary>
        private void StopHoverTimer()
        {
            _hoverTimer.Stop();
        }

        /// <summary>
        /// 重新开始悬停计时器
        /// </summary>
        private void RestartHoverTimer()
        {
            StopHoverTimer();
            StartHoverTimer();
        }

        /// <summary>
        /// 显示工具提示
        /// </summary>
        private void ShowToolTip()
        {
            if (!string.IsNullOrEmpty(Description))
            {
                _toolTip.Content = Description;
                _toolTip.Placement = TooltipPlacement;
                _toolTip.IsOpen = true;
            }
        }

        /// <summary>
        /// 隐藏工具提示
        /// </summary>
        private void HideToolTip()
        {
            _toolTip.IsOpen = false;
        }

        /// <summary>
        /// 描述属性变化事件
        /// </summary>
        private void OnDescriptionChanged(object sender, EventArgs e)
        {
            _toolTip.Content = Description;
        }

        #endregion

        #region 重写方法

        /// <summary>
        /// 重写OnContentChanged方法
        /// </summary>
        protected override void OnContentChanged(object oldContent, object newContent)
        {
            base.OnContentChanged(oldContent, newContent);

            // 如果没有设置描述，默认使用按钮内容
            if (string.IsNullOrEmpty(Description) && newContent != null)
            {
                Description = newContent.ToString();
            }
        }

        /// <summary>
        /// 重写OnMouseUp方法
        /// </summary>
        protected override void OnMouseUp(MouseButtonEventArgs e)
        {
            base.OnMouseUp(e);

            // 点击时隐藏工具提示
            HideToolTip();
            StopHoverTimer();
        }

        #endregion
    }
}
