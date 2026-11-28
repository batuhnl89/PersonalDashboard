using System;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using PersonalDashboard.Dialogs;
using PersonalDashboard.Models;
using PersonalDashboard.ViewModels;

namespace PersonalDashboard.Views
{
    public partial class NotesView : UserControl
    {
        private readonly CollectionViewSource _notesViewSource = new CollectionViewSource();
        private string _activeFilter = "All";
        private MainViewModel? _subscribedVm;

        private static readonly Brush ActiveTabBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#A34563"));

        public NotesView()
        {
            InitializeComponent();
            Loaded += NotesView_Loaded;
            Unloaded += NotesView_Unloaded;
        }

        private MainViewModel? VM => DataContext as MainViewModel;

        private void NotesView_Loaded(object sender, RoutedEventArgs e)
        {
            UnsubscribeEvents();

            if (VM != null)
            {
                var currentSelection = NotesList.SelectedItem as NoteItem;

                _notesViewSource.Source = VM.Notes;
                _notesViewSource.Filter += NotesViewSource_Filter;

                var view = _notesViewSource.View;
                if (view != null)
                {
                    view.SortDescriptions.Clear();
                    view.SortDescriptions.Add(new SortDescription(nameof(NoteItem.IsPinned), ListSortDirection.Descending));
                    view.SortDescriptions.Add(new SortDescription(nameof(NoteItem.CreatedAt), ListSortDirection.Descending));
                    view.SortDescriptions.Add(new SortDescription(nameof(NoteItem.Id), ListSortDirection.Descending));

                    if (view is ListCollectionView lcv)
                    {
                        lcv.IsLiveSorting = true;
                        lcv.IsLiveFiltering = true;
                        lcv.LiveSortingProperties.Clear();
                        lcv.LiveSortingProperties.Add(nameof(NoteItem.IsPinned));
                        lcv.LiveSortingProperties.Add(nameof(NoteItem.CreatedAt));
                        lcv.LiveFilteringProperties.Clear();
                        lcv.LiveFilteringProperties.Add(nameof(NoteItem.IsPinned));
                        lcv.LiveFilteringProperties.Add(nameof(NoteItem.Title));
                        lcv.LiveFilteringProperties.Add(nameof(NoteItem.Content));
                    }

                    NotesList.ItemsSource = view;
                }

                _subscribedVm = VM;
                _subscribedVm.Notes.CollectionChanged += Notes_CollectionChanged;
                _subscribedVm.PropertyChanged += VM_PropertyChanged;

                UpdateFilterTabVisuals();
                RefreshNotesView(preferredSelection: currentSelection, selectFirstIfEmpty: currentSelection == null);
            }
        }

        private void NotesView_Unloaded(object sender, RoutedEventArgs e)
        {
            UnsubscribeEvents();
        }

        private void UnsubscribeEvents()
        {
            _notesViewSource.Filter -= NotesViewSource_Filter;
            if (_subscribedVm != null)
            {
                _subscribedVm.Notes.CollectionChanged -= Notes_CollectionChanged;
                _subscribedVm.PropertyChanged -= VM_PropertyChanged;
                _subscribedVm = null;
            }
        }

        private void Notes_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            RefreshNotesView();
        }

        private void VM_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MainViewModel.TotalNotes) ||
                e.PropertyName == nameof(MainViewModel.PinnedNotesCount))
            {
                UpdateCountersAndEmptyStates();
            }
        }

        private bool MatchesSearch(NoteItem note)
        {
            string query = SearchBox?.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(query))
                return true;

            bool titleMatch = !string.IsNullOrEmpty(note.Title) &&
                              note.Title.Contains(query, StringComparison.OrdinalIgnoreCase);
            bool contentMatch = !string.IsNullOrEmpty(note.Content) &&
                                note.Content.Contains(query, StringComparison.OrdinalIgnoreCase);
            return titleMatch || contentMatch;
        }

        private void NotesViewSource_Filter(object sender, FilterEventArgs e)
        {
            if (e.Item is not NoteItem note)
            {
                e.Accepted = false;
                return;
            }

            if (_activeFilter == "Pinned" && !note.IsPinned)
            {
                e.Accepted = false;
                return;
            }

            e.Accepted = MatchesSearch(note);
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            RefreshNotesView();
        }

        private void FilterTab_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.Tag is string filter && _activeFilter != filter)
            {
                _activeFilter = filter;
                UpdateFilterTabVisuals();
                RefreshNotesView();
            }
        }

        private void UpdateFilterTabVisuals()
        {
            bool isAll = _activeFilter == "All";

            AllFilterTab.BorderBrush = isAll ? ActiveTabBrush : Brushes.Transparent;
            PinnedFilterTab.BorderBrush = !isAll ? ActiveTabBrush : Brushes.Transparent;

            if (TryFindResource("Text.NoteTitle") is Style activeStyle &&
                TryFindResource("Text.NoteSnippet") is Style inactiveStyle)
            {
                AllFilterLabel.Style = isAll ? activeStyle : inactiveStyle;
                PinnedFilterLabel.Style = !isAll ? activeStyle : inactiveStyle;
            }
        }

        private void RefreshNotesView(NoteItem? preferredSelection = null, bool selectFirstIfEmpty = false)
        {
            var targetSelection = preferredSelection ?? (NotesList.SelectedItem as NoteItem);

            _notesViewSource.View?.Refresh();

            if (targetSelection != null && NotesList.Items.Contains(targetSelection))
            {
                NotesList.SelectedItem = targetSelection;
            }
            else if (selectFirstIfEmpty && NotesList.Items.Count > 0)
            {
                NotesList.SelectedIndex = 0;
            }
            else
            {
                NotesList.SelectedItem = null;
            }

            UpdateCountersAndEmptyStates();
        }

        private void NotesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateCountersAndEmptyStates();
        }

        private void UpdateCountersAndEmptyStates()
        {
            if (VM == null) return;

            string query = SearchBox?.Text?.Trim() ?? string.Empty;
            bool hasSearch = !string.IsNullOrEmpty(query);

            int matchingAll = hasSearch ? VM.Notes.Count(MatchesSearch) : VM.TotalNotes;
            int matchingPinned = hasSearch ? VM.Notes.Count(n => n.IsPinned && MatchesSearch(n)) : VM.PinnedNotesCount;

            AllFilterCount.Text = matchingAll.ToString();
            PinnedFilterCount.Text = matchingPinned.ToString();

            int visibleCount = NotesList.Items.Count;

            if (visibleCount == 0)
            {
                string emptyMessage;
                if (VM.TotalNotes == 0)
                {
                    emptyMessage = "No notes";
                    RightEmptyText.Text = "No notes yet";
                }
                else if (hasSearch)
                {
                    emptyMessage = "No matching notes";
                    RightEmptyText.Text = "No matching notes";
                }
                else
                {
                    emptyMessage = "No pinned notes";
                    RightEmptyText.Text = "No pinned notes";
                }

                LeftEmptyText.Text = emptyMessage;
                LeftEmptyText.Visibility = Visibility.Visible;
                RightEmptyText.Visibility = Visibility.Visible;
            }
            else
            {
                LeftEmptyText.Visibility = Visibility.Collapsed;
                if (NotesList.SelectedItem == null)
                {
                    RightEmptyText.Text = "Select a note to view it";
                    RightEmptyText.Visibility = Visibility.Visible;
                }
                else
                {
                    RightEmptyText.Visibility = Visibility.Collapsed;
                }
            }
        }

        private NoteItem? ResolveNote(object sender)
        {
            if (sender is Button btn && btn.Tag is NoteItem tagNote)
                return tagNote;
            if (sender is FrameworkElement fe && fe.DataContext is NoteItem dcNote)
                return dcNote;
            return NotesList.SelectedItem as NoteItem;
        }

        private void NewNoteButton_Click(object sender, RoutedEventArgs e)
        {
            if (VM == null) return;

            var note = new NoteItem
            {
                CreatedAt = DateTime.Now,
                IsPinned = false
            };

            var dlg = new NoteEditDialog(note, isNew: true) { Owner = Window.GetWindow(this) };
            if (dlg.ShowDialog() == true)
            {
                try
                {
                    VM.AddNoteCommand.Execute(note);
                    RefreshNotesView(preferredSelection: note);
                    if (NotesList.SelectedItem != null)
                    {
                        NotesList.ScrollIntoView(NotesList.SelectedItem);
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Failed to add note: {ex.Message}");
                }
            }
        }

        private void EditNoteButton_Click(object sender, RoutedEventArgs e)
        {
            if (VM == null) return;
            var note = ResolveNote(sender);
            if (note == null) return;

            string originalTitle = note.Title;
            string originalContent = note.Content;
            DateTime originalCreatedAt = note.CreatedAt;
            bool originalIsPinned = note.IsPinned;

            var dlg = new NoteEditDialog(note, isNew: false) { Owner = Window.GetWindow(this) };
            if (dlg.ShowDialog() == true)
            {
                try
                {
                    VM.UpdateNoteCommand.Execute(note);
                    RefreshNotesView(preferredSelection: note);
                }
                catch (Exception ex)
                {
                    note.Title = originalTitle;
                    note.Content = originalContent;
                    note.CreatedAt = originalCreatedAt;
                    note.IsPinned = originalIsPinned;
                    RefreshNotesView(preferredSelection: note);
                    System.Diagnostics.Debug.WriteLine($"Failed to update note: {ex.Message}");
                }
            }
        }

        private void DeleteNoteButton_Click(object sender, RoutedEventArgs e)
        {
            if (VM == null) return;
            var note = ResolveNote(sender);
            if (note == null) return;

            var dlg = new DeleteConfirmDialog(note.Title) { Owner = Window.GetWindow(this) };
            if (dlg.ShowDialog() == true)
            {
                int currentIndex = NotesList.Items.IndexOf(note);
                try
                {
                    VM.DeleteNoteCommand.Execute(note);
                    _notesViewSource.View?.Refresh();

                    if (NotesList.Items.Count > 0 && currentIndex >= 0)
                    {
                        int nextIndex = Math.Min(Math.Max(0, currentIndex), NotesList.Items.Count - 1);
                        NotesList.SelectedIndex = nextIndex;
                    }
                    else
                    {
                        NotesList.SelectedItem = null;
                    }
                    UpdateCountersAndEmptyStates();
                }
                catch (Exception ex)
                {
                    RefreshNotesView(preferredSelection: note);
                    System.Diagnostics.Debug.WriteLine($"Failed to delete note: {ex.Message}");
                }
            }
        }

        private void PinNoteButton_Click(object sender, RoutedEventArgs e)
        {
            if (VM == null) return;
            var note = ResolveNote(sender);
            if (note == null) return;

            try
            {
                VM.TogglePinCommand.Execute(note);
                RefreshNotesView(preferredSelection: note);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to toggle note pin: {ex.Message}");
            }
        }
    }
}
