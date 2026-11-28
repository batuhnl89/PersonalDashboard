using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace PersonalDashboard.Converters
{
    public class BoolToWidthConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool b && b)
            {
                if (parameter != null && double.TryParse(parameter.ToString(), out double w)) return w;
                return 184.0;
            }
            return 46.0;
        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
    }
}
