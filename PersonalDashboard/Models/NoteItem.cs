using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace PersonalDashboard.Models
{
    public class NoteItem : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private string _title = string.Empty;
        private string _content = string.Empty;
        private DateTime _createdAt = DateTime.Now;
        private DateTime? _updatedAt;
        private bool _isPinned;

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

        public string Content
        {
            get => _content;
            set
            {
                if (_content == value) return;
                _content = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SnippetDisplay));
            }
        }

        public string SnippetDisplay => string.IsNullOrWhiteSpace(_content)
            ? string.Empty
            : _content.Replace("\r\n", " ").Replace("\n", " ").Replace("\r", " ").Trim();

        public DateTime CreatedAt
        {
            get => _createdAt;
            set
            {
                if (_createdAt == value) return;
                _createdAt = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(DateDisplay));
            }
        }

        public DateTime? UpdatedAt
        {
            get => _updatedAt;
            set
            {
                if (_updatedAt == value) return;
                _updatedAt = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(UpdatedAtDisplay));
            }
        }

        public string UpdatedAtDisplay => _updatedAt.HasValue
            ? $"Updated {_updatedAt.Value.ToString("dd MMM yyyy, HH:mm", CultureInfo.InvariantCulture)}"
            : string.Empty;

        public string DateDisplay => _createdAt.Date == DateTime.Today
            ? "TODAY"
            : _createdAt.ToString("dd MMM", CultureInfo.InvariantCulture).ToUpperInvariant();

        public bool IsPinned
        {
            get => _isPinned;
            set
            {
                if (_isPinned == value) return;
                _isPinned = value;
                OnPropertyChanged();
            }
        }

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
