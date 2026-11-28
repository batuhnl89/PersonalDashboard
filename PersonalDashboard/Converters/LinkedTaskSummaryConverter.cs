using System;
using System.Collections;
using System.Globalization;
using System.Windows.Data;

namespace PersonalDashboard.Converters
{
    public class LinkedTaskSummaryConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is IEnumerable tasks)
            {
                int total = 0, done = 0;
                foreach (var t in tasks)
                {
                    total++;
                    var prop = t.GetType().GetProperty("IsCompleted");
                    if (prop != null && prop.GetValue(t) is true) done++;
                }
                return $"{done} / {total} Done";
            }
            return "0 / 0 Done";
        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
    }
}
