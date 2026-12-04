using System.ComponentModel;
using System.ComponentModel.DataAnnotations.Schema;
using System.Runtime.CompilerServices;

namespace PersonalDashboard.Models
{
    public enum TaskPriority
    {
        Low = 0,
        Medium = 1,
        High = 2
    }

    public class TaskItem : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private string _title = string.Empty;
        private string _project = string.Empty;
        private string _description = string.Empty;
        private DateTime? _dueDate;
        private DateTime? _completedAt;
        private bool _isCompleted;
        private bool _isUrgent;
        private TaskPriority _priority = TaskPriority.Medium;
    private int? _goalId;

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

        public string Project
        {
            get => _project;
            set
            {
                if (_project == value) return;
                _project = value;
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
            }
        }

        public TaskPriority Priority
        {
            get => _priority;
            set
            {
                if (_priority == value) return;
                _priority = value;
                OnPropertyChanged();
            }
        }

        public int? GoalId
        {
            get => _goalId;
            set
            {
                if (_goalId == value) return;
                _goalId = value;
                OnPropertyChanged();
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
                OnPropertyChanged(nameof(IsOverdue));
            }
        }

        public DateTime? CompletedAt
        {
            get => _completedAt;
            set
            {
                if (_completedAt == value) return;
                _completedAt = value;
                OnPropertyChanged();
            }
        }

        public bool IsCompleted
        {
            get => _isCompleted;
            set
            {
                if (_isCompleted == value) return;
                _isCompleted = value;
                _completedAt = value ? (_completedAt ?? DateTime.Now) : null;
                OnPropertyChanged();
                OnPropertyChanged(nameof(CompletedAt));
                OnPropertyChanged(nameof(IsOverdue));
            }
        }

        [NotMapped]
        public bool IsOverdue => !IsCompleted && DueDate.HasValue && DueDate.Value.Date < DateTime.Today;

        public bool IsUrgent
        {
            get => _isUrgent;
            set
            {
                if (_isUrgent == value) return;
                _isUrgent = value;
                OnPropertyChanged();
            }
        }

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
