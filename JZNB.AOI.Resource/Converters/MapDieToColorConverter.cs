using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Media;

namespace JZNB.AOI.Resource.Converters
{
    public class MapDieToColorConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values.Length >= 5)
            {
                bool isMarkDie = values[0] as bool? ?? false;
                bool isSampleDie = values[1] as bool? ?? false;
                bool isDisabledDie = values[2] as bool? ?? false;
                bool isTrainDie = values[3] as bool? ?? false; // 如果有训练晶粒属性
                bool isGood = values[4] as bool? ?? true;

                // 优先级顺序：标记晶粒 > 样本晶粒 > 禁用晶粒 > 训练晶粒 > 良品/不良品
                if (isMarkDie)
                {
                    return new SolidColorBrush(Colors.Yellow);
                }

                if (isSampleDie)
                {
                    return new SolidColorBrush(Colors.Orange);
                }

                if (isDisabledDie)
                {
                    return new SolidColorBrush(Color.FromArgb(255, 150, 150, 150));
                }

                if (isTrainDie)
                {
                    return new SolidColorBrush(Colors.Blue); // 训练晶粒：蓝色
                }

                if (!isGood)
                {
                    return new SolidColorBrush(Colors.Red);
                }

                return new SolidColorBrush(Colors.Green);
            }

            return new SolidColorBrush(Colors.Transparent);
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
