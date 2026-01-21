using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;

namespace JZNB.AOI.Controls.Views.Recipe
{
    public partial class ShapeModelFindArgEditor : UserControl, INotifyPropertyChanged
    {
        public ShapeModelFindArgEditor()
        {
            InitializeComponent();
            PropertyItems = new ObservableCollection<PropertyItem>();
            DataContext = this;
        }

        public static readonly DependencyProperty ModelProperty = DependencyProperty.Register(
            "Model", typeof(object), typeof(ShapeModelFindArgEditor), new PropertyMetadata(null, OnModelChanged));

        public object Model
        {
            get => GetValue(ModelProperty);
            set => SetValue(ModelProperty, value);
        }

        public static readonly DependencyProperty IsEditorVisibleProperty = DependencyProperty.Register(
            "IsEditorVisible", typeof(bool), typeof(ShapeModelFindArgEditor), new PropertyMetadata(true, OnIsEditorVisibleChanged));

        public bool IsEditorVisible
        {
            get => (bool)GetValue(IsEditorVisibleProperty);
            set => SetValue(IsEditorVisibleProperty, value);
        }

        private static void OnIsEditorVisibleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ShapeModelFindArgEditor ed)
            {
                ed.Visibility = (bool)e.NewValue ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private static void OnModelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ShapeModelFindArgEditor ed)
            {
                ed.UpdatePropertyItems();
            }
        }

        public ObservableCollection<PropertyItem> PropertyItems { get; }

        private void UpdatePropertyItems()
        {
            PropertyItems.Clear();
            if (Model == null) return;
            var props = Model.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && p.CanWrite)
                .OrderBy(p => p.Name);
            foreach (var p in props)
            {
                var val = p.GetValue(Model);
                PropertyItems.Add(new PropertyItem { Name = p.Name, Value = val?.ToString() ?? string.Empty, Property = p });
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        private void OnPropertyItemChanged(PropertyItem item)
        {
            if (Model == null || item == null) return;
            try
            {
                var prop = item.Property;
                if (prop == null) return;
                var targetType = prop.PropertyType;
                object converted = Convert.ChangeType(item.Value, targetType);
                prop.SetValue(Model, converted);
            }
            catch
            {
                // ignore conversion errors
            }
        }

        public class PropertyItem : INotifyPropertyChanged
        {
            public string Name { get; set; }
            public PropertyInfo Property { get; set; }

            private string _value;
            public string Value
            {
                get => _value;
                set
                {
                    if (_value == value) return;
                    _value = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
                    // find parent editor and notify change
                    // simple approach: walk logical tree
                   // var parent = Application.Current?.Windows.OfType<Window>().SelectMany(w => w.LogicalChildren()).OfType<ShapeModelFindArgEditor>().FirstOrDefault();
                    //parent?.OnPropertyItemChanged(this);
                }
            }

            public event PropertyChangedEventHandler PropertyChanged;
        }
    }
}
