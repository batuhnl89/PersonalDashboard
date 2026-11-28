using System;
using System.Collections;
using System.Globalization;
using System.Windows.Data;

namespace PersonalDashboard.Converters
{
    public class GoalTaskCountMultiConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values.Length >= 2 && values[0] is int goalId && values[1] is IEnumerable tasks)
            {
                int count = 0;
                foreach (var t in tasks)
                {
                    var prop = t.GetType().GetProperty("GoalId");
                    if (prop != null)
                    {
                        var v = prop.GetValue(t);
                        if (v is int id && id == goalId) count++;
                    }
                }
                return count;
            }
            return 0;
        }
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotImplementedException();
    }
}
