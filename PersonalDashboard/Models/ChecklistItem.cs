using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PersonalDashboard.Models
{
    public class ChecklistItem : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private int _id;
        private int _milestoneId;
        private string _text = string.Empty;
        private bool _isCompleted;
        private DateTime _createdAt = DateTime.Now;

        public int Id
        {
            get => _id;
            set { if (_id == value) return; _id = value; OnPropertyChanged(); }
        }

        public int MilestoneId
        {
            get => _milestoneId;
            set { if (_milestoneId == value) return; _milestoneId = value; OnPropertyChanged(); }
        }

        public MilestoneItem? Milestone { get; set; }

        public string Text
        {
            get => _text;
            set { if (_text == value) return; _text = value; OnPropertyChanged(); }
        }

        public bool IsCompleted
        {
            get => _isCompleted;
            set { if (_isCompleted == value) return; _isCompleted = value; OnPropertyChanged(); }
        }

        public DateTime CreatedAt
        {
            get => _createdAt;
            set { if (_createdAt == value) return; _createdAt = value; OnPropertyChanged(); }
        }

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
