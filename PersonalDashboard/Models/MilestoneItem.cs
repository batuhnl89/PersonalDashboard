using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PersonalDashboard.Models
{
    public enum MilestoneType
    {
        Checklist = 0,
        Numeric = 1,
        Simple = 2
    }

    public class MilestoneItem : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private int _id;
        private int _goalId;
        private string _title = string.Empty;
        private string _description = string.Empty;
        private MilestoneType _type = MilestoneType.Checklist;
        private bool _isCompleted;
        private int _currentValue;
        private int _targetValue;
        private string _unit = string.Empty;
        private DateTime? _dueDate;
        private int _sortOrder;
        private DateTime _createdAt = DateTime.Now;
        private DateTime? _completedAt;

        public int Id
        {
            get => _id;
            set { if (_id == value) return; _id = value; OnPropertyChanged(); }
        }

        public int GoalId
        {
            get => _goalId;
            set { if (_goalId == value) return; _goalId = value; OnPropertyChanged(); }
        }

        public GoalItem? Goal { get; set; }

        public ICollection<MilestoneProgressEntry> ProgressEntries { get; set; } = new List<MilestoneProgressEntry>();

        public string Title
        {
            get => _title;
            set { if (_title == value) return; _title = value; OnPropertyChanged(); }
        }

        public string Description
        {
            get => _description;
            set { if (_description == value) return; _description = value; OnPropertyChanged(); }
        }

        public MilestoneType Type
        {
            get => _type;
            set
            {
                if (_type == value) return;
                _type = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsSimple));
                OnPropertyChanged(nameof(IsChecklist));
                OnPropertyChanged(nameof(ShowProgressPlaceholder));
                OnPropertyChanged(nameof(HasChecklistItems));
                OnPropertyChanged(nameof(IsChecklistEmpty));
                OnPropertyChanged(nameof(ProgressPercentage));
                OnPropertyChanged(nameof(IsCompleted));
            }
        }

        public bool IsCompleted
        {
            get => _isCompleted;
            set
            {
                if (_isCompleted == value) return;
                _isCompleted = value;
                OnPropertyChanged();
                if (value && _completedAt == null) _completedAt = DateTime.Now;
                if (!value) _completedAt = null;
                OnPropertyChanged(nameof(CompletedAt));
                OnPropertyChanged(nameof(ProgressPercentage));
            }
        }

        public int CurrentValue
        {
            get => _currentValue;
            set
            {
                if (_currentValue == value) return;
                _currentValue = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ProgressPercentage));
                if (_type == MilestoneType.Numeric)
                {
                    bool completed = _targetValue > 0 && _currentValue >= _targetValue;
                    if (completed != _isCompleted)
                    {
                        _isCompleted = completed;
                        OnPropertyChanged(nameof(IsCompleted));
                        _completedAt = completed ? DateTime.Now : null;
                        OnPropertyChanged(nameof(CompletedAt));
                    }
                }
            }
        }

        public int TargetValue
        {
            get => _targetValue;
            set
            {
                if (_targetValue == value) return;
                _targetValue = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ProgressPercentage));
                if (_type == MilestoneType.Numeric)
                {
                    bool completed = _targetValue > 0 && _currentValue >= _targetValue;
                    if (completed != _isCompleted)
                    {
                        _isCompleted = completed;
                        OnPropertyChanged(nameof(IsCompleted));
                        _completedAt = completed ? DateTime.Now : null;
                        OnPropertyChanged(nameof(CompletedAt));
                    }
                }
            }
        }

        public string Unit
        {
            get => _unit;
            set { if (_unit == value) return; _unit = value; OnPropertyChanged(); }
        }

        public DateTime? DueDate
        {
            get => _dueDate;
            set { if (_dueDate == value) return; _dueDate = value; OnPropertyChanged(); }
        }

        public int SortOrder
        {
            get => _sortOrder;
            set { if (_sortOrder == value) return; _sortOrder = value; OnPropertyChanged(); }
        }

        public DateTime CreatedAt
        {
            get => _createdAt;
            set { if (_createdAt == value) return; _createdAt = value; OnPropertyChanged(); }
        }

        public DateTime? CompletedAt
        {
            get => _completedAt;
            set { if (_completedAt == value) return; _completedAt = value; OnPropertyChanged(); }
        }

        public MilestoneItem()
        {
            ChecklistItems.CollectionChanged += ChecklistItems_CollectionChanged;
        }

        public ObservableCollection<ChecklistItem> ChecklistItems { get; set; } = new ObservableCollection<ChecklistItem>();

        private void ChecklistItems_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null)
            {
                foreach (ChecklistItem item in e.NewItems)
                {
                    item.PropertyChanged += ChecklistItem_PropertyChanged;
                }
            }

            if (e.OldItems != null)
            {
                foreach (ChecklistItem item in e.OldItems)
                {
                    item.PropertyChanged -= ChecklistItem_PropertyChanged;
                }
            }

            OnPropertyChanged(nameof(ProgressPercentage));
            OnPropertyChanged(nameof(CompletedChecklistCount));
            OnPropertyChanged(nameof(TotalChecklistCount));
            OnPropertyChanged(nameof(ChecklistProgressText));
            OnPropertyChanged(nameof(HasChecklistItems));
            OnPropertyChanged(nameof(IsChecklistEmpty));
        }

        private void ChecklistItem_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ChecklistItem.IsCompleted))
            {
                OnPropertyChanged(nameof(ProgressPercentage));
                OnPropertyChanged(nameof(CompletedChecklistCount));
                OnPropertyChanged(nameof(TotalChecklistCount));
                OnPropertyChanged(nameof(ChecklistProgressText));
            }
        }

        public bool IsSimple => Type == MilestoneType.Simple;

        public bool IsChecklist => Type == MilestoneType.Checklist;

        public bool ShowProgressPlaceholder => Type == MilestoneType.Numeric;

        public int CompletedChecklistCount => ChecklistItems?.Count(i => i.IsCompleted) ?? 0;

        public int TotalChecklistCount => ChecklistItems?.Count ?? 0;

        public bool HasChecklistItems => IsChecklist && TotalChecklistCount > 0;

        public bool IsChecklistEmpty => IsChecklist && TotalChecklistCount == 0;

        public string ChecklistProgressText => TotalChecklistCount == 0 ? "0/0" : $"{CompletedChecklistCount}/{TotalChecklistCount}";

        public int ProgressPercentage
        {
            get
            {
                if (_type == MilestoneType.Simple)
                {
                    return _isCompleted ? 100 : 0;
                }

                if (_type == MilestoneType.Checklist)
                {
                    if (ChecklistItems == null || ChecklistItems.Count == 0) return 0;
                    int total = ChecklistItems.Count;
                    int completed = ChecklistItems.Count(i => i.IsCompleted);
                    int checklistPct = (int)Math.Round(completed * 100.0 / total);
                    if (checklistPct < 0) checklistPct = 0;
                    if (checklistPct > 100) checklistPct = 100;
                    return checklistPct;
                }

                if (_targetValue <= 0) return 0;
                int pct = (int)Math.Round((_currentValue * 100.0) / _targetValue);
                if (pct < 0) pct = 0;
                if (pct > 100) pct = 100;
                return pct;
            }
        }

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
