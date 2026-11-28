using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PersonalDashboard.Models
{
    public class HabitHeatmapDay : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private DateTime _date;
        public DateTime Date
        {
            get => _date;
            set { if (_date == value) return; _date = value; OnPropertyChanged(); }
        }

        private string _dayNumber = string.Empty;
        public string DayNumber
        {
            get => _dayNumber;
            set { if (_dayNumber == value) return; _dayNumber = value; OnPropertyChanged(); }
        }

        private int _completedCount;
        public int CompletedCount
        {
            get => _completedCount;
            set { if (_completedCount == value) return; _completedCount = value; OnPropertyChanged(); }
        }

        private bool _isToday;
        public bool IsToday
        {
            get => _isToday;
            set { if (_isToday == value) return; _isToday = value; OnPropertyChanged(); }
        }

        private int _intensityLevel;
        public int IntensityLevel
        {
            get => _intensityLevel;
            set { if (_intensityLevel == value) return; _intensityLevel = value; OnPropertyChanged(); }
        }

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class HabitDayDetailItem
    {
        public string Title { get; set; } = string.Empty;
        public bool IsCompleted { get; set; }
        public string StatusText => IsCompleted ? "COMPLETED" : "NOT COMPLETED";
    }
}
