using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PersonalDashboard.Models
{
    public class DailyProgressItem : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public int Id { get; set; }
        public int HabitItemId { get; set; }

        private DateTime _date = DateTime.SpecifyKind(DateTime.Today, DateTimeKind.Unspecified);
        public DateTime Date
        {
            get => _date;
            set
            {
                DateTime normalized = DateTime.SpecifyKind(value.Date, DateTimeKind.Unspecified);
                if (_date == normalized) return;
                _date = normalized;
                OnPropertyChanged();
            }
        }

        private bool _isCompleted;
        public bool IsCompleted
        {
            get => _isCompleted;
            set
            {
                if (_isCompleted == value) return;
                _isCompleted = value;
                OnPropertyChanged();
            }
        }

        private bool _isToday;
        public bool IsToday
        {
            get => _isToday;
            set
            {
                if (_isToday == value) return;
                _isToday = value;
                OnPropertyChanged();
            }
        }

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
