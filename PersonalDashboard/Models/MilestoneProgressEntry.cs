using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PersonalDashboard.Models
{
    public enum MilestoneProgressEntryType
    {
        Addition = 0,
        Correction = 1
    }

    public class MilestoneProgressEntry : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private int _id;
        private int _milestoneId;
        private DateTime _entryDate = DateTime.Today;
        private DateTime _createdAt = DateTime.Now;
        private int _previousValue;
        private int _changeAmount;
        private int _newValue;
        private MilestoneProgressEntryType _entryType = MilestoneProgressEntryType.Addition;
        private string? _note;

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

        public DateTime EntryDate
        {
            get => _entryDate;
            set { if (_entryDate == value) return; _entryDate = value; OnPropertyChanged(); }
        }

        public DateTime CreatedAt
        {
            get => _createdAt;
            set { if (_createdAt == value) return; _createdAt = value; OnPropertyChanged(); }
        }

        public int PreviousValue
        {
            get => _previousValue;
            set { if (_previousValue == value) return; _previousValue = value; OnPropertyChanged(); }
        }

        public int ChangeAmount
        {
            get => _changeAmount;
            set { if (_changeAmount == value) return; _changeAmount = value; OnPropertyChanged(); }
        }

        public int NewValue
        {
            get => _newValue;
            set { if (_newValue == value) return; _newValue = value; OnPropertyChanged(); }
        }

        public MilestoneProgressEntryType EntryType
        {
            get => _entryType;
            set { if (_entryType == value) return; _entryType = value; OnPropertyChanged(); }
        }

        public string? Note
        {
            get => _note;
            set { if (_note == value) return; _note = value; OnPropertyChanged(); }
        }

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
