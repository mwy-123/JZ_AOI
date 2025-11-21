using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace JZNB.AOI.Controls
{

    /// <summary>
    /// 枚举ComboBox控件
    /// </summary>
    public class EnumComboBox : ComboBox
    {
        #region 依赖属性

        /// <summary>
        /// 枚举类型依赖属性
        /// </summary>
        public static readonly DependencyProperty EnumTypeProperty =
            DependencyProperty.Register("EnumType", typeof(Type), typeof(EnumComboBox),
                new PropertyMetadata(null, OnEnumTypeChanged));

        /// <summary>
        /// 选中项依赖属性
        /// </summary>
        public static readonly DependencyProperty SelectedEnumProperty =
            DependencyProperty.Register("SelectedEnum", typeof(object), typeof(EnumComboBox),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedEnumChanged));

        /// <summary>
        /// 是否显示枚举描述依赖属性
        /// </summary>
        public static readonly DependencyProperty ShowDescriptionProperty =
            DependencyProperty.Register("ShowDescription", typeof(bool), typeof(EnumComboBox),
                new PropertyMetadata(true, OnShowDescriptionChanged));

        #endregion

        #region 属性

        /// <summary>
        /// 枚举类型
        /// </summary>
        public Type EnumType
        {
            get => (Type)GetValue(EnumTypeProperty);
            set => SetValue(EnumTypeProperty, value);
        }

        /// <summary>
        /// 选中的枚举值
        /// </summary>
        public object SelectedEnum
        {
            get => GetValue(SelectedEnumProperty);
            set => SetValue(SelectedEnumProperty, value);
        }

        /// <summary>
        /// 是否显示枚举描述
        /// </summary>
        public bool ShowDescription
        {
            get => (bool)GetValue(ShowDescriptionProperty);
            set => SetValue(ShowDescriptionProperty, value);
        }

        #endregion

        #region 构造函数

        public EnumComboBox()
        {
            // 订阅选择变化事件
            SelectionChanged += OnSelectionChanged;

            // 初始化控件
            InitializeComboBox();
        }

        #endregion

        #region 事件处理

        /// <summary>
        /// 枚举类型改变时的回调
        /// </summary>
        private static void OnEnumTypeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is EnumComboBox enumComboBox)
            {
                enumComboBox.UpdateItems();
            }
        }

        /// <summary>
        /// 选中枚举改变时的回调
        /// </summary>
        private static void OnSelectedEnumChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is EnumComboBox enumComboBox)
            {
                enumComboBox.UpdateSelectedItem();
            }
        }

        /// <summary>
        /// 显示描述属性改变时的回调
        /// </summary>
        private static void OnShowDescriptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is EnumComboBox enumComboBox)
            {
                enumComboBox.UpdateItems();
            }
        }

        /// <summary>
        /// ComboBox选择变化事件
        /// </summary>
        private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SelectedItem is EnumComboBoxItem enumItem)
            {
                SelectedEnum = enumItem.Value;
            }
        }

        #endregion

        #region 私有方法

        /// <summary>
        /// 初始化ComboBox
        /// </summary>
        private void InitializeComboBox()
        {
            // 设置默认样式
            ItemTemplate = CreateDefaultItemTemplate();
        }

        /// <summary>
        /// 创建默认项模板
        /// </summary>
        private DataTemplate CreateDefaultItemTemplate()
        {
            var template = new DataTemplate();

            // 创建TextBlock显示枚举项
            var textBlock = new FrameworkElementFactory(typeof(TextBlock));
            textBlock.SetBinding(TextBlock.TextProperty, new Binding("DisplayText"));

            template.VisualTree = textBlock;
            return template;
        }

        /// <summary>
        /// 更新ComboBox项
        /// </summary>
        private void UpdateItems()
        {
            Items.Clear();

            if (EnumType != null && EnumType.IsEnum)
            {
                var enumItems = GetEnumItems(EnumType);
                foreach (var item in enumItems)
                {
                    Items.Add(item);
                }

                UpdateSelectedItem();
            }
        }

        /// <summary>
        /// 更新选中项
        /// </summary>
        private void UpdateSelectedItem()
        {
            if (SelectedEnum != null && Items.Count > 0)
            {
                var selectedItem = Items.Cast<EnumComboBoxItem>()
                    .FirstOrDefault(item => item.Value.Equals(SelectedEnum));

                if (selectedItem != null)
                {
                    SelectedItem = selectedItem;
                }
            }
            else
            {
                SelectedItem = null;
            }
        }

        /// <summary>
        /// 获取枚举项列表
        /// </summary>
        private List<EnumComboBoxItem> GetEnumItems(Type enumType)
        {
            var items = new List<EnumComboBoxItem>();
            var enumValues = Enum.GetValues(enumType);

            foreach (var value in enumValues)
            {
                var item = new EnumComboBoxItem
                {
                    Value = value,
                    DisplayText = ShowDescription ? GetEnumDisplayName(value) : value.ToString()
                };
                items.Add(item);
            }

            return items;
        }

        /// <summary>
        /// 获取枚举值的描述
        /// </summary>
        private string GetEnumDisplayName(object enumValue)
        {
            var fieldInfo = enumValue.GetType().GetField(enumValue.ToString());
            if (fieldInfo != null)
            {
                var attributes = (DisplayAttribute[])fieldInfo.GetCustomAttributes(typeof(DisplayAttribute), false);
                if (attributes.Length > 0)
                {
                    return attributes[0].Name;
                }
            }
            return enumValue.ToString();
        }
        #endregion
    }

    /// <summary>
    /// 枚举ComboBox项
    /// </summary>
    public class EnumComboBoxItem
    {
        /// <summary>
        /// 枚举值
        /// </summary>
        public object Value { get; set; }

        /// <summary>
        /// 显示文本
        /// </summary>
        public string DisplayText { get; set; }

        public override string ToString()
        {
            return DisplayText ?? Value?.ToString() ?? string.Empty;
        }
    }
}
