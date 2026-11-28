using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PersonalDashboard.Models
{
    public class WeekDayItem : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private string _label = string.Empty;
        public string Label
        {
            get => _label;
            set { if (_label == value) return; _label = value; OnPropertyChanged(); }
        }

        private double _barHeight;
        public double BarHeight
        {
            get => _barHeight;
            set { if (_barHeight == value) return; _barHeight = value; OnPropertyChanged(); }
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
