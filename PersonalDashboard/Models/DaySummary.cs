using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PersonalDashboard.Models
{
    public class DaySummary : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private DateTime _date;
        public DateTime Date
        {
            get => _date;
            set { if (_date == value) return; _date = value; OnPropertyChanged(); }
        }

        private int _taskCount;
        public int TaskCount
        {
            get => _taskCount;
            set { if (_taskCount == value) return; _taskCount = value; OnPropertyChanged(); }
        }

        private int _completedCount;
        public int CompletedCount
        {
            get => _completedCount;
            set { if (_completedCount == value) return; _completedCount = value; OnPropertyChanged(); }
        }

        public double Progress => TaskCount == 0 ? 0 : (double)CompletedCount / TaskCount * 100.0;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
