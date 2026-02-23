using System;
using System.Globalization;
using System.Windows.Data;

namespace TrashGo
{
    /// <summary>
    /// Slider值转换为宽度的转换器
    /// </summary>
    public class SliderValueToWidthConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is double doubleValue)
            {
                // 将Slider的值(0.5-1.0)映射到宽度(25-50像素)
                return doubleValue * 50;
            }
            return 0;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
