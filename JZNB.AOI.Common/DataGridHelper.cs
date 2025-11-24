using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace JZNB.AOI.Common
{
    public class DataGridHelper
    {

        public static bool GetSelectAll(DependencyObject obj)
        {
            return (bool)obj.GetValue(SelectAllProperty);
        }

        public static void SetSelectAll(DependencyObject obj, bool value)
        {
            obj.SetValue(SelectAllProperty, value);
        }

        // Using a DependencyProperty as the backing store for SelectAll.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty SelectAllProperty =
            DependencyProperty.RegisterAttached("SelectAll", typeof(bool), typeof(DataGridHelper), new PropertyMetadata(false, SelectAllChanged));

        private static void SelectAllChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var dg = d as DataGrid;
            if (dg != null)
            {
                if ((bool)e.NewValue)
                {
                    dg.SelectAll();
                }
                else
                {
                    dg.SelectedItems.Clear();
                }
            }
        }
        public static readonly DependencyProperty ToggleSelectionProperty =
            DependencyProperty.RegisterAttached("ToggleSelection", typeof(bool),
                typeof(DataGridHelper),
                new PropertyMetadata(false, OnToggleSelectionChanged));

        public static bool GetToggleSelection(DependencyObject obj)
        {
            return (bool)obj.GetValue(ToggleSelectionProperty);
        }

        public static void SetToggleSelection(DependencyObject obj, bool value)
        {
            obj.SetValue(ToggleSelectionProperty, value);
        }

        private static void OnToggleSelectionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is DataGrid dataGrid)
            {
                if ((bool)e.NewValue)
                {
                    dataGrid.PreviewMouseLeftButtonDown += DataGrid_PreviewMouseLeftButtonDown;
                }
                else
                {
                    dataGrid.PreviewMouseLeftButtonDown -= DataGrid_PreviewMouseLeftButtonDown;
                }
            }
        }

        private static void DataGrid_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var dataGrid = sender as DataGrid;
            if (dataGrid == null) return;

            var dep = e.OriginalSource as DependencyObject;

            // 查找DataGridRow
            while (dep != null && !(dep is DataGridRow))
            {
                dep = VisualTreeHelper.GetParent(dep);
            }

            if (dep is DataGridRow row)
            {
                // 如果没有按下Ctrl、Shift等修饰键
                if (Keyboard.Modifiers == ModifierKeys.None)
                {
                    // 切换选择状态
                    row.IsSelected = !row.IsSelected;
                    e.Handled = true;
                }
            }
        }
    }
}
