using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace JZNB.AOI.Recipe.Crack.Helpers
{
    public static class GridHelper
    {
        #region RowCount 附加属性
        public static int GetRowCount(DependencyObject obj)
        {
            return (int)obj.GetValue(RowCountProperty);
        }

        public static void SetRowCount(DependencyObject obj, int value)
        {
            obj.SetValue(RowCountProperty, value);
        }

        public static readonly DependencyProperty RowCountProperty =
            DependencyProperty.RegisterAttached(
                "RowCount",
                typeof(int),
                typeof(GridHelper),
                new PropertyMetadata(0, OnRowCountChanged));




        private static void OnRowCountChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is Grid grid)
            {
                grid.RowDefinitions.Clear();
                int count = (int)e.NewValue;
                for (int i = 0; i < count; i++)
                {
                    grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                }
            }
        }

        #endregion

        #region ColCount 附加属性


        public static int GetColCount(DependencyObject obj)
        {
            return (int)obj.GetValue(ColCountProperty);
        }

        public static void SetColCount(DependencyObject obj, int value)
        {
            obj.SetValue(ColCountProperty, value);
        }

        public static readonly DependencyProperty ColCountProperty =
            DependencyProperty.RegisterAttached("ColCount", typeof(int), typeof(GridHelper), new PropertyMetadata(0, OnColCountChanged));

        private static void OnColCountChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is Grid grid)
            {
                grid.ColumnDefinitions.Clear();
                int count = (int)e.NewValue;
                for (int i = 0; i < count; i++)
                {
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                }
            }
        }


        #endregion

    }
}
