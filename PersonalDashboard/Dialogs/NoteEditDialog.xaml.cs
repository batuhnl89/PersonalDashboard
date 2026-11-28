using System;
using System.Windows;
using PersonalDashboard.Models;

namespace PersonalDashboard.Dialogs
{
    public partial class NoteEditDialog : Window
    {
        private readonly NoteItem _originalNote;
        private readonly NoteItem _editNote;

        public NoteItem Note => _originalNote;

        public NoteEditDialog(NoteItem note, bool isNew = false)
        {
            InitializeComponent();
            _originalNote = note ?? throw new ArgumentNullException(nameof(note));
            _editNote = new NoteItem
            {
                Id = note.Id,
                Title = note.Title,
                Content = note.Content,
                CreatedAt = note.CreatedAt == default ? DateTime.Now : note.CreatedAt,
                IsPinned = note.IsPinned
            };
            Title = isNew ? "New Note" : "Edit Note";
            HeaderText.Text = isNew ? "New Note" : "Edit Note";
            DataContext = _editNote;
            Loaded += (s, e) => TitleBox.Focus();
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_editNote.Title))
            {
                ErrorText.Text = "Title is required.";
                ErrorText.Visibility = Visibility.Visible;
                return;
            }

            _originalNote.Title = _editNote.Title.Trim();
            _originalNote.Content = _editNote.Content ?? string.Empty;
            _originalNote.CreatedAt = _editNote.CreatedAt;
            _originalNote.IsPinned = _editNote.IsPinned;

            ErrorText.Visibility = Visibility.Collapsed;
            try { DialogResult = true; } catch (InvalidOperationException) { Close(); }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            try { DialogResult = false; } catch (InvalidOperationException) { Close(); }
        }
    }
}
