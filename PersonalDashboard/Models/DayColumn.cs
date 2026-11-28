using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PersonalDashboard.Models
{
    public class DayColumn : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private DateTime _date;
        public DateTime Date
        {
            get => _date;
            set { if (_date == value) return; _date = value; OnPropertyChanged(); OnPropertyChanged(nameof(DayName)); }
        }

        public string DayName => _date.ToString("ddd");

        private bool _isToday;
        public bool IsToday
        {
            get => _isToday;
            set { if (_isToday == value) return; _isToday = value; OnPropertyChanged(); }
        }

        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set { if (_isSelected == value) return; _isSelected = value; OnPropertyChanged(); }
        }

        private bool _isLast;
        public bool IsLast
        {
            get => _isLast;
            set { if (_isLast == value) return; _isLast = value; OnPropertyChanged(); }
        }

        public ObservableCollection<TaskItem> Tasks { get; } = new ObservableCollection<TaskItem>();

protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
{
    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

        public int TotalCount => Tasks.Count;
        public int CompletedCount => Tasks.Count(t => t.IsCompleted);
        public string CountText => $"{CompletedCount}/{TotalCount}";

        public DayColumn()
        {
            Tasks.CollectionChanged += (s, e) =>
            {
                OnPropertyChanged(nameof(TotalCount));
                OnPropertyChanged(nameof(CompletedCount));
                OnPropertyChanged(nameof(CountText));
            };
        }
    }
}
