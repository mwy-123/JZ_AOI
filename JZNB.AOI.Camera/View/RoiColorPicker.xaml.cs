using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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

namespace JZNB.AOI.Camera.View
{
    /// <summary>
    /// ROI颜色选择器控件
    /// </summary>
    public partial class RoiColorPicker : UserControl, INotifyPropertyChanged
    {
        #region 依赖属性

        /// <summary>
        /// 选中的Halcon颜色名称
        /// </summary>
        public static readonly DependencyProperty SelectedHalconColorProperty =
            DependencyProperty.Register(
                nameof(SelectedHalconColor),
                typeof(string),
                typeof(RoiColorPicker),
                new FrameworkPropertyMetadata(
                    "green",
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnSelectedHalconColorChanged));

        public string SelectedHalconColor
        {
            get => (string)GetValue(SelectedHalconColorProperty);
            set => SetValue(SelectedHalconColorProperty, value);
        }

        /// <summary>
        /// 是否显示自定义颜色选择器
        /// </summary>
        public static readonly DependencyProperty ShowCustomColorPickerProperty =
            DependencyProperty.Register(
                nameof(ShowCustomColorPicker),
                typeof(bool),
                typeof(RoiColorPicker),
                new PropertyMetadata(true));

        public bool ShowCustomColorPicker
        {
            get => (bool)GetValue(ShowCustomColorPickerProperty);
            set => SetValue(ShowCustomColorPickerProperty, value);
        }

        #endregion

        #region 私有字段

        /// <summary>
        /// 是否正在内部更新（防止循环更新）
        /// </summary>
        private bool _isInternalUpdate;

        /// <summary>
        /// Halcon颜色名称到WPF颜色的映射
        /// </summary>
        private static readonly Dictionary<string, Color> HalconColorMap = new(StringComparer.OrdinalIgnoreCase)
        {
            { "green", Colors.Green },
            { "red", Colors.Red },
            { "blue", Colors.Blue },
            { "yellow", Colors.Yellow },
            { "cyan", Colors.Cyan },
            { "magenta", Colors.Magenta },
            { "orange", Colors.Orange },
            { "white", Colors.White },
            { "black", Colors.Black },
            { "pink", Colors.Pink },
            { "coral", Colors.Coral },
            { "lime", Colors.Lime },
            { "gold", Colors.Gold },
            { "violet", Colors.Violet },
            { "navy", Colors.Navy },
            { "olive", Colors.Olive }
        };

        #endregion

        #region 属性

        /// <summary>
        /// 预设颜色列表
        /// </summary>
        public ObservableCollection<ColorItem> PresetColors { get; } = new();

        /// <summary>
        /// 自定义颜色
        /// </summary>
        public Color CustomColor
        {
            get => _customColor;
            set
            {
                if (_customColor != value)
                {
                    _customColor = value;
                    OnPropertyChanged(nameof(CustomColor));
                }
            }
        }
        private Color _customColor = Colors.Green;

        /// <summary>
        /// 当前选中的颜色项
        /// </summary>
        public ColorItem? SelectedColorItem
        {
            get => _selectedColorItem;
            set
            {
                if (_selectedColorItem != value)
                {
                    // 取消旧选中
                    if (_selectedColorItem != null)
                        _selectedColorItem.IsSelected = false;

                    _selectedColorItem = value;

                    // 设置新选中
                    if (_selectedColorItem != null)
                    {
                        _selectedColorItem.IsSelected = true;

                        // 更新依赖属性（如果不是内部更新）
                        if (!_isInternalUpdate)
                        {
                            SelectedHalconColor = _selectedColorItem.ColorName;
                        }

                        // 更新当前颜色预览
                        UpdateCurrentColorPreview(_selectedColorItem.ColorName);
                    }

                    OnPropertyChanged(nameof(SelectedColorItem));
                }
            }
        }
        private ColorItem? _selectedColorItem;

        #endregion

        #region 事件

        /// <summary>
        /// 颜色改变事件
        /// </summary>
        public event EventHandler<string>? ColorChanged;

        #endregion

        #region 构造函数

        public RoiColorPicker()
        {
            InitializeComponent();
            DataContext = this;
            InitializePresetColors();
        }

        #endregion

        #region 初始化

        private void InitializePresetColors()
        {
            PresetColors.Add(new ColorItem("green", "绿色", new SolidColorBrush(Colors.Green)));
            PresetColors.Add(new ColorItem("red", "红色", new SolidColorBrush(Colors.Red)));
            PresetColors.Add(new ColorItem("blue", "蓝色", new SolidColorBrush(Colors.Blue)));
            PresetColors.Add(new ColorItem("yellow", "黄色", new SolidColorBrush(Colors.Yellow)));
            PresetColors.Add(new ColorItem("cyan", "青色", new SolidColorBrush(Colors.Cyan)));
            PresetColors.Add(new ColorItem("magenta", "品红", new SolidColorBrush(Colors.Magenta)));
            PresetColors.Add(new ColorItem("orange", "橙色", new SolidColorBrush(Colors.Orange)));
            PresetColors.Add(new ColorItem("white", "白色", new SolidColorBrush(Colors.White)));
            PresetColors.Add(new ColorItem("black", "黑色", new SolidColorBrush(Colors.Black)));
            PresetColors.Add(new ColorItem("pink", "粉色", new SolidColorBrush(Colors.Pink)));
            PresetColors.Add(new ColorItem("coral", "珊瑚色", new SolidColorBrush(Colors.Coral)));
            PresetColors.Add(new ColorItem("lime", "酸橙色", new SolidColorBrush(Colors.Lime)));
            PresetColors.Add(new ColorItem("gold", "金色", new SolidColorBrush(Colors.Gold)));
            PresetColors.Add(new ColorItem("violet", "紫色", new SolidColorBrush(Colors.Violet)));
            PresetColors.Add(new ColorItem("navy", "海军蓝", new SolidColorBrush(Colors.Navy)));
            PresetColors.Add(new ColorItem("olive", "橄榄色", new SolidColorBrush(Colors.Olive)));

            // 默认选中绿色
            _isInternalUpdate = true;
            SelectedColorItem = PresetColors[0];
            _isInternalUpdate = false;
        }

        #endregion

        #region 事件处理

        /// <summary>
        /// 依赖属性变更回调
        /// </summary>
        private static void OnSelectedHalconColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is RoiColorPicker picker && e.NewValue is string colorName)
            {
                picker.OnSelectedHalconColorChangedInternal(colorName);
            }
        }

        /// <summary>
        /// 内部处理颜色变更
        /// </summary>
        private void OnSelectedHalconColorChangedInternal(string colorName)
        {
            if (string.IsNullOrEmpty(colorName)) return;

            // 防止循环更新
            if (_isInternalUpdate) return;

            _isInternalUpdate = true;
            try
            {
                // 更新选择状态
                UpdateSelectionFromColorName(colorName);

                // 更新颜色预览
                UpdateCurrentColorPreview(colorName);

                // 触发事件
                ColorChanged?.Invoke(this, colorName);
            }
            finally
            {
                _isInternalUpdate = false;
            }
        }

        /// <summary>
        /// 根据颜色名称更新选择状态
        /// </summary>
        private void UpdateSelectionFromColorName(string colorName)
        {
            // 在预设颜色中查找
            var preset = PresetColors.FirstOrDefault(c =>
                c.ColorName.Equals(colorName, StringComparison.OrdinalIgnoreCase));

            if (preset != null)
            {
                // 找到预设颜色
                if (_selectedColorItem != preset)
                {
                    if (_selectedColorItem != null)
                        _selectedColorItem.IsSelected = false;

                    _selectedColorItem = preset;
                    _selectedColorItem.IsSelected = true;
                    OnPropertyChanged(nameof(SelectedColorItem));
                }
            }
            else
            {
                // 可能是自定义颜色（#RRGGBB格式）
                if (colorName.StartsWith("#") && colorName.Length == 7)
                {
                    try
                    {
                        var color = (Color)ColorConverter.ConvertFromString(colorName);
                        CustomColor = color;

                        // 取消预设颜色的选择
                        if (_selectedColorItem != null)
                        {
                            _selectedColorItem.IsSelected = false;
                            _selectedColorItem = null;
                            OnPropertyChanged(nameof(SelectedColorItem));
                        }
                    }
                    catch
                    {
                        // 解析失败，忽略
                    }
                }
            }
        }

        /// <summary>
        /// 更新当前颜色预览
        /// </summary>
        private void UpdateCurrentColorPreview(string colorName)
        {
            try
            {
                Color color;

                if (colorName.StartsWith("#") && colorName.Length == 7)
                {
                    // 自定义颜色
                    color = (Color)ColorConverter.ConvertFromString(colorName);
                }
                else if (HalconColorMap.TryGetValue(colorName, out var mappedColor))
                {
                    // 预设颜色
                    color = mappedColor;
                }
                else
                {
                    // 默认绿色
                    color = Colors.Green;
                }

                // 更新预览
                if (CurrentColorBrush != null)
                {
                    CurrentColorBrush.Color = color;
                }
            }
            catch
            {
                // 忽略错误
            }
        }

        /// <summary>
        /// 预设颜色点击事件
        /// </summary>
        private void PresetColor_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is ColorItem colorItem)
            {
                // 设置选中项，这会触发属性更新
                SelectedColorItem = colorItem;

                // 触发颜色改变事件
                ColorChanged?.Invoke(this, colorItem.ColorName);
            }
        }

        /// <summary>
        /// 应用自定义颜色点击事件
        /// </summary>
        private void ApplyCustomColor_Click(object sender, RoutedEventArgs e)
        {
            // 将WPF Color转换为Halcon格式（#RRGGBB）
            string hexColor = $"#{CustomColor.R:X2}{CustomColor.G:X2}{CustomColor.B:X2}";

            // 取消预设颜色的选择
            if (_selectedColorItem != null)
            {
                _selectedColorItem.IsSelected = false;
                _selectedColorItem = null;
                OnPropertyChanged(nameof(SelectedColorItem));
            }

            // 检查是否已存在该颜色
            var existingItem = PresetColors.FirstOrDefault(c =>
                c.ColorName.Equals(hexColor, StringComparison.OrdinalIgnoreCase));

            if (existingItem != null)
            {
                // 如果已存在，直接选中
                SelectedColorItem = existingItem;
            }
            else
            {
                // 添加到预设列表末尾
                var newItem = new ColorItem(hexColor, hexColor, new SolidColorBrush(CustomColor));
                PresetColors.Add(newItem);
                SelectedColorItem = newItem;
            }

            // 更新依赖属性
            SelectedHalconColor = hexColor;

            // 触发颜色改变事件
            ColorChanged?.Invoke(this, hexColor);
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 设置颜色（供外部调用）
        /// </summary>
        /// <param name="colorName">Halcon颜色名称</param>
        public void SetColor(string colorName)
        {
            if (string.IsNullOrEmpty(colorName)) return;
            SelectedHalconColor = colorName;
        }

        /// <summary>
        /// 获取当前颜色
        /// </summary>
        /// <returns>Halcon颜色名称</returns>
        public string GetColor()
        {
            return SelectedHalconColor ?? "green";
        }

        /// <summary>
        /// 将Halcon颜色名称转换为WPF颜色
        /// </summary>
        /// <param name="halconColor">Halcon颜色名称</param>
        /// <returns>WPF颜色</returns>
        public static Color HalconColorToWpfColor(string halconColor)
        {
            if (string.IsNullOrEmpty(halconColor))
                return Colors.Green;

            // 检查是否是十六进制颜色
            if (halconColor.StartsWith("#") && halconColor.Length == 7)
            {
                try
                {
                    return (Color)ColorConverter.ConvertFromString(halconColor);
                }
                catch
                {
                    return Colors.Green;
                }
            }

            // 查找预设颜色
            if (HalconColorMap.TryGetValue(halconColor, out var color))
            {
                return color;
            }

            return Colors.Green;
        }

        /// <summary>
        /// 将WPF颜色转换为Halcon颜色名称
        /// </summary>
        /// <param name="color">WPF颜色</param>
        /// <returns>Halcon颜色名称</returns>
        public static string WpfColorToHalconColor(Color color)
        {
            // 查找匹配的预设颜色
            foreach (var kvp in HalconColorMap)
            {
                if (kvp.Value == color)
                {
                    return kvp.Key;
                }
            }

            // 返回十六进制格式
            return $"#{color.R:X2}{color.G:X2}{color.B:X2}";
        }

        #endregion

        #region INotifyPropertyChanged

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        #endregion
    }

    /// <summary>
    /// 颜色项
    /// </summary>
    public class ColorItem : INotifyPropertyChanged
    {
        /// <summary>
        /// Halcon颜色名称
        /// </summary>
        public string ColorName { get; set; }

        /// <summary>
        /// 显示名称
        /// </summary>
        public string DisplayName { get; set; }

        /// <summary>
        /// 颜色画刷
        /// </summary>
        public Brush ColorBrush { get; set; }

        /// <summary>
        /// 是否选中
        /// </summary>
        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
                }
            }
        }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="colorName">Halcon颜色名称</param>
        /// <param name="displayName">显示名称</param>
        /// <param name="brush">颜色画刷</param>
        public ColorItem(string colorName, string displayName, Brush brush)
        {
            ColorName = colorName;
            DisplayName = displayName;
            ColorBrush = brush;
        }

        public event PropertyChangedEventHandler? PropertyChanged;
    }
}