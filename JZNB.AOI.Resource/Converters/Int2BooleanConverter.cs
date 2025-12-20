using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;

namespace JZNB.AOI.Resource.Converters
{
    public class Int2BooleanConverter : IValueConverter
    {
        // 核心：源数据（整数）→ 目标数据（布尔）
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int count) // 判断传入的是不是整数
            {
                return count > 0; // 规则：数量>0返回true，否则false
            }
            return false; // 非整数默认返回false
        }

        // 反向转换（一般用不到，因为IsEnabled是只读的）
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
