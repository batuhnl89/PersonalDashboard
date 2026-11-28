using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations.Schema;
using System.Runtime.CompilerServices;

namespace PersonalDashboard.Models
{
    public enum GoalProgressMode
    {
        Manual = 0,
        Automatic = 1
    }
    public class GoalItem : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private string _title = string.Empty;
        private string _description = string.Empty;
        private int _progress;
        private DateTime? _dueDate;
        private bool _isCompleted;
        private bool _isSelected;
        private string _status = "ON TRACK";
        private GoalProgressMode _progressMode = GoalProgressMode.Manual;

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

        public string Description
        {
            get => _description;
            set
            {
                if (_description == value) return;
                _description = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(DescriptionDisplay));
            }
        }

        public string DescriptionDisplay => string.IsNullOrWhiteSpace(_description) ? "No description available." : _description;

        public int Progress
        {
            get => _progress;
            set
            {
                if (_progress == value) return;
                _progress = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(StatusDisplay));
            }
        }

        public DateTime? DueDate
        {
            get => _dueDate;
            set
            {
                if (_dueDate == value) return;
                _dueDate = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(StatusDisplay));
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
                OnPropertyChanged(nameof(StatusDisplay));
            }
        }

        [NotMapped]
        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected == value) return;
                _isSelected = value;
                OnPropertyChanged();
            }
        }

        public string Status
        {
            get => _status;
            set
            {
                if (_status == value) return;
                _status = value;
                OnPropertyChanged();
            }
        }

        public string StatusDisplay
        {
            get
            {
                if (IsCompleted || Progress >= 100) return "COMPLETED";
                if (DueDate.HasValue && DueDate.Value.Date < DateTime.Today) return "OVERDUE";
                return "ON TRACK";
            }
        }

        public GoalProgressMode ProgressMode
        {
            get => _progressMode;
            set
            {
                if (_progressMode == value) return;
                _progressMode = value;
                OnPropertyChanged();
            }
        }

public ObservableCollection<SubtaskItem> Subtasks { get; set; } = new ObservableCollection<SubtaskItem>();

private ICollection<MilestoneItem> _milestones = new ObservableCollection<MilestoneItem>();

        public GoalItem()
        {
            Milestones = _milestones;
        }

public ICollection<MilestoneItem> Milestones
{
    get => _milestones;
    set
    {
        if (_milestones != null)
        {
            if (_milestones is INotifyCollectionChanged oldNc)
                oldNc.CollectionChanged -= Milestones_CollectionChanged;
            foreach (var m in _milestones.OfType<INotifyPropertyChanged>())
                m.PropertyChanged -= Milestone_PropertyChanged;
        }
        _milestones = value ?? new ObservableCollection<MilestoneItem>();
        if (_milestones is INotifyCollectionChanged newNc)
            newNc.CollectionChanged += Milestones_CollectionChanged;
        foreach (var m in _milestones.OfType<INotifyPropertyChanged>())
            m.PropertyChanged += Milestone_PropertyChanged;
        OnPropertyChanged(nameof(Milestones));
        OnPropertyChanged(nameof(MilestoneProgress));
    }
}

public int MilestoneProgress
{
    get
    {
        if (Milestones.Count == 0) return 0;
        return (int)Math.Round(Milestones.Average(m => m.ProgressPercentage));
    }
}

private void Milestones_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
{
    OnPropertyChanged(nameof(MilestoneProgress));
    if (e.NewItems != null)
    {
        foreach (MilestoneItem m in e.NewItems)
        {
            m.PropertyChanged += Milestone_PropertyChanged;
        }
    }
    if (e.OldItems != null)
    {
        foreach (MilestoneItem m in e.OldItems)
        {
            m.PropertyChanged -= Milestone_PropertyChanged;
        }
    }
}

private void Milestone_PropertyChanged(object? sender, PropertyChangedEventArgs e)
{
    if (e.PropertyName == nameof(MilestoneItem.ProgressPercentage) ||
        e.PropertyName == nameof(MilestoneItem.IsCompleted) ||
        e.PropertyName == nameof(MilestoneItem.CurrentValue) ||
        e.PropertyName == nameof(MilestoneItem.TargetValue))
    {
        OnPropertyChanged(nameof(MilestoneProgress));
    }
}

public DateTime DueDateSort => DueDate ?? DateTime.MaxValue;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
