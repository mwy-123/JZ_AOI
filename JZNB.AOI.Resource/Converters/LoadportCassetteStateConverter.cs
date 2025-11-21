using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows;
using JZNB.AOI.Common;

namespace JZNB.AOI.Resource.Converters
{
    public class LoadportCassetteStateConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            FoupDockState loadportCassetteState = (FoupDockState)value;
            return loadportCassetteState != FoupDockState.Dock ? Visibility.Hidden : Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value;
        }
    }
}
