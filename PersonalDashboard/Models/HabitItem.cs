using System.Collections.ObjectModel;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Runtime.CompilerServices;

namespace PersonalDashboard.Models
{
    public class HabitItem : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private string _title = string.Empty;
        private int _completedThisWeek;
        private int _targetThisWeek;
        private bool _isCompletedToday;
        private int _currentStreak;
        private int _longestStreak;

        public int Id { get; set; }

        public string Title
        {
            get => _title;
            set
            {
                if (_title == value) return;
                _title = value;
                OnPropertyChanged();
            }
        }

        public int CompletedThisWeek
        {
            get => _completedThisWeek;
            set
            {
                if (_completedThisWeek == value) return;
                _completedThisWeek = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(FrequencyText));
            }
        }

        public int TargetThisWeek
        {
            get => _targetThisWeek;
            set
            {
                if (_targetThisWeek == value) return;
                _targetThisWeek = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(FrequencyText));
            }
        }

        public bool IsCompletedToday
        {
            get => _isCompletedToday;
            set
            {
                if (_isCompletedToday == value) return;
                _isCompletedToday = value;
                OnPropertyChanged();
            }
        }

        public string FrequencyText => $"{CompletedThisWeek}/{TargetThisWeek} this week";

        [NotMapped]
        public int CurrentStreak
        {
            get => _currentStreak;
            set
            {
                if (_currentStreak == value) return;
                _currentStreak = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(StreakSummaryText));
            }
        }

        [NotMapped]
        public int LongestStreak
        {
            get => _longestStreak;
            set
            {
                if (_longestStreak == value) return;
                _longestStreak = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(StreakSummaryText));
            }
        }

        [NotMapped]
        public string StreakSummaryText => $"Streak: {CurrentStreak}d · Best: {LongestStreak}d";

        [NotMapped]
        public bool IsToday => true;

        private ObservableCollection<DailyProgressItem> _weeklyProgress = new ObservableCollection<DailyProgressItem>();

        public HabitItem()
        {
            _weeklyProgress.CollectionChanged += WeeklyProgress_CollectionChanged;
        }

        public ObservableCollection<DailyProgressItem> WeeklyProgress
        {
            get => _weeklyProgress;
            set
            {
                if (_weeklyProgress == value) return;
                if (_weeklyProgress != null)
                {
                    _weeklyProgress.CollectionChanged -= WeeklyProgress_CollectionChanged;
                    foreach (var oldItem in _weeklyProgress)
                    {
                        oldItem.PropertyChanged -= DailyItem_PropertyChanged;
                    }
                }
                _weeklyProgress = value ?? new ObservableCollection<DailyProgressItem>();
                _weeklyProgress.CollectionChanged += WeeklyProgress_CollectionChanged;
                foreach (var item in _weeklyProgress)
                {
                    item.PropertyChanged += DailyItem_PropertyChanged;
                }
                UpdateCompletedCount();
                OnPropertyChanged();
            }
        }

        private void WeeklyProgress_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null)
            {
                foreach (DailyProgressItem item in e.NewItems)
                {
                    item.PropertyChanged += DailyItem_PropertyChanged;
                }
            }
            if (e.OldItems != null)
            {
                foreach (DailyProgressItem item in e.OldItems)
                {
                    item.PropertyChanged -= DailyItem_PropertyChanged;
                }
            }
            UpdateCompletedCount();
        }

        private void DailyItem_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(DailyProgressItem.IsCompleted) || e.PropertyName == nameof(DailyProgressItem.IsToday))
            {
                UpdateCompletedCount();
            }
        }

        private void UpdateCompletedCount()
        {
            CompletedThisWeek = _weeklyProgress.Count(x => x.IsCompleted);
            var todayItem = _weeklyProgress.FirstOrDefault(x => x.IsToday);
            if (todayItem != null)
            {
                IsCompletedToday = todayItem.IsCompleted;
            }
        }

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
