using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace JZNB.AOI.ViewTool.RecipeTool
{
    public class BooleanToColorConverter : IValueConverter
    {
        public Brush TrueBrush { get; set; } = Brushes.Black;
        public Brush FalseBrush { get; set; } = Brushes.Gray;

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool flag = value is bool b && b;
            return flag ? TrueBrush : FalseBrush; 

        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}