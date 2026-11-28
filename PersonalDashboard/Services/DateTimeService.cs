using System;
using System.Globalization;

namespace PersonalDashboard.Services
{
    public interface IDateTimeService
    {
        DateTime Now { get; }

        DateTime Today { get; }

        DateTime GetWeekStart(DateTime date);

        DateTime GetWeekEnd(DateTime date);

        DateTime GetNextWeekStart(DateTime date);

        bool IsInSameWeek(DateTime targetDate, DateTime referenceDate);

        int GetIsoWeekOfYear(DateTime date);

        int GetIsoYear(DateTime date);

        string GetWeekRangeString(DateTime date);

        string GetGreeting(DateTime time);
    }

    public class DateTimeService : IDateTimeService
    {
        public DateTime Now => DateTime.Now;

        public DateTime Today => DateTime.Today;

        public DateTime GetWeekStart(DateTime date)
        {
            int diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
            return date.Date.AddDays(-diff);
        }

        public DateTime GetWeekEnd(DateTime date)
        {
            return GetWeekStart(date).AddDays(6);
        }

        public DateTime GetNextWeekStart(DateTime date)
        {
            return GetWeekStart(date).AddDays(7);
        }

        public bool IsInSameWeek(DateTime targetDate, DateTime referenceDate)
        {
            DateTime weekStart = GetWeekStart(referenceDate);
            DateTime nextWeekStart = GetNextWeekStart(referenceDate);
            DateTime target = targetDate.Date;
            return target >= weekStart && target < nextWeekStart;
        }

        public int GetIsoWeekOfYear(DateTime date)
        {
            return ISOWeek.GetWeekOfYear(date);
        }

        public int GetIsoYear(DateTime date)
        {
            return ISOWeek.GetYear(date);
        }

        public string GetWeekRangeString(DateTime date)
        {
            DateTime start = GetWeekStart(date);
            DateTime end = GetWeekEnd(date);

            if (start.Year == end.Year)
            {
                return $"{start.ToString("dd MMM", CultureInfo.InvariantCulture)} – {end.ToString("dd MMM yyyy", CultureInfo.InvariantCulture)}";
            }
            return $"{start.ToString("dd MMM yyyy", CultureInfo.InvariantCulture)} – {end.ToString("dd MMM yyyy", CultureInfo.InvariantCulture)}";
        }

        public string GetGreeting(DateTime time)
        {
            int hour = time.Hour;

            if (hour >= 5 && hour < 12)
            {
                return "Good morning";
            }
            if (hour >= 12 && hour < 18)
            {
                return "Good afternoon";
            }
            if (hour >= 18 && hour < 22)
            {
                return "Good evening";
            }

            return "Good night";
        }
    }
}
