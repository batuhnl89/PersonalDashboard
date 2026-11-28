using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PersonalDashboard.Models
{
    public class DailyActivityItem : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public int Id { get; set; }
private DateTime _date;
        public DateTime Date
        {
            get => _date;
            set { if (_date == value) return; _date = value; OnPropertyChanged(); }
        }

        private string _dayLabel = string.Empty;
        public string DayLabel
        {
            get => _dayLabel;
            set { if (_dayLabel == value) return; _dayLabel = value; OnPropertyChanged(); }
        }

        private double _score;
        public double Score
        {
            get => _score;
            set { if (_score == value) return; _score = value; OnPropertyChanged(); }
        }

        private bool _isToday;
        public bool IsToday
        {
            get => _isToday;
            set { if (_isToday == value) return; _isToday = value; OnPropertyChanged(); }
        }

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
