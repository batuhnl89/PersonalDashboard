using System;
using System.Collections;
using System.Globalization;
using System.Windows.Data;

namespace PersonalDashboard.Converters
{
    public class GoalTaskCountConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int goalId && parameter is IEnumerable tasks)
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
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
    }
}
