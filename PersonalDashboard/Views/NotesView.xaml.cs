using System;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using PersonalDashboard.Dialogs;
using PersonalDashboard.Models;
using PersonalDashboard.Services;
using PersonalDashboard.ViewModels;

namespace PersonalDashboard.Views
{
    public partial class NotesView : UserControl
    {
        private readonly CollectionViewSource _notesViewSource = new CollectionViewSource();
        private readonly DispatcherTimer _autoSaveTimer;
        private string _activeFilter = "All";
        private MainViewModel? _subscribedVm;
        private NoteItem? _dirtyNote;
        private bool _isSwitchingNote;
        private bool _isPreviewMode;

        private static Brush ActiveTabBrush => Application.Current?.TryFindResource("Brush.Accent") as Brush ?? Brushes.Gray;

        public NotesView()
        {
            InitializeComponent();
            _autoSaveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            _autoSaveTimer.Tick += AutoSaveTimer_Tick;
            Loaded += NotesView_Loaded;
            Unloaded += NotesView_Unloaded;
            ThemeService.ThemeChanged += OnThemeChanged;
        }

        private void OnThemeChanged(string _)
        {
            Dispatcher.Invoke(() =>
            {
                if (_isPreviewMode)
                {
                    RenderMarkdownPreview();
                }
                UpdateCountersAndEmptyStates();
            });
        }

        private MainViewModel? VM => DataContext as MainViewModel;

        private void NotesView_Loaded(object sender, RoutedEventArgs e)
        {
            UnsubscribeEvents();

            if (VM != null)
            {
                var currentSelection = VM.SelectedNote ?? (NotesList.SelectedItem as NoteItem);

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
            FlushPendingSave();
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
            else if (e.PropertyName == nameof(MainViewModel.SelectedNote) && VM?.SelectedNote != null)
            {
                if (!ReferenceEquals(NotesList.SelectedItem, VM.SelectedNote))
                {
                    RefreshNotesView(preferredSelection: VM.SelectedNote);
                    if (NotesList.SelectedItem != null)
                    {
                        NotesList.ScrollIntoView(NotesList.SelectedItem);
                    }
                }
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

            _isSwitchingNote = true;
            try
            {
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
            }
            finally
            {
                _isSwitchingNote = false;
            }

            UpdateCountersAndEmptyStates();
        }

        private void NotesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_dirtyNote != null && !ReferenceEquals(_dirtyNote, NotesList.SelectedItem))
            {
                FlushPendingSave();
            }

            if (SaveStatusText != null)
            {
                SaveStatusText.Text = string.Empty;
            }

            if (VM != null && NotesList.SelectedItem is NoteItem selected)
            {
                VM.SelectedNote = selected;
            }

            UpdateNoteStats();
            if (_isPreviewMode)
            {
                RenderMarkdownPreview();
            }
            UpdateCountersAndEmptyStates();
        }

        private void TogglePreviewButton_Click(object sender, RoutedEventArgs e)
        {
            FlushPendingSave();
            _isPreviewMode = !_isPreviewMode;
            ApplyEditorMode();
        }

        private void ApplyEditorMode()
        {
            if (NoteContentBox == null || NoteMarkdownViewer == null || TogglePreviewButton == null) return;

            if (_isPreviewMode)
            {
                RenderMarkdownPreview();
                NoteContentBox.Visibility = Visibility.Collapsed;
                NoteMarkdownViewer.Visibility = Visibility.Visible;
                TogglePreviewButton.Content = "Edit";
            }
            else
            {
                NoteMarkdownViewer.Visibility = Visibility.Collapsed;
                NoteContentBox.Visibility = Visibility.Visible;
                TogglePreviewButton.Content = "Preview";
            }
        }

        private void UpdateNoteStats()
        {
            if (NoteStatsText == null) return;
            if (NotesList.SelectedItem is not NoteItem note)
            {
                NoteStatsText.Text = string.Empty;
                return;
            }

            string content = note.Content ?? string.Empty;
            int charCount = content.Length;
            int wordCount = string.IsNullOrWhiteSpace(content)
                ? 0
                : Regex.Matches(content, @"\S+").Count;
            NoteStatsText.Text = $"{wordCount} words · {charCount} chars";
        }

        private void RenderMarkdownPreview()
        {
            if (NoteMarkdownViewer == null) return;
            var primaryBrush = Application.Current?.TryFindResource("Brush.TextPrimary") as Brush ?? Brushes.White;
            var accentBrush = Application.Current?.TryFindResource("Brush.Accent") as Brush ?? primaryBrush;
            var mutedBrush = Application.Current?.TryFindResource("Brush.BorderSubtle") as Brush ?? Brushes.Gray;
            var codeBgBrush = Application.Current?.TryFindResource("Brush.SurfaceRaised") as Brush ?? Brushes.Transparent;

            var doc = new FlowDocument
            {
                PagePadding = new Thickness(12, 8, 12, 8),
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 13,
                Foreground = primaryBrush,
                Background = Brushes.Transparent
            };

            string content = (NotesList.SelectedItem as NoteItem)?.Content ?? string.Empty;
            string[] lines = content.Replace("\r\n", "\n").Split('\n');

            foreach (string rawLine in lines)
            {
                string trimmed = rawLine.Trim();
                if (string.IsNullOrEmpty(trimmed))
                {
                    continue;
                }

                if (trimmed == "---" || trimmed == "***")
                {
                    doc.Blocks.Add(new BlockUIContainer(new Border
                    {
                        Height = 1,
                        Background = mutedBrush,
                        Margin = new Thickness(0, 8, 0, 8)
                    }));
                    continue;
                }

                if (trimmed.StartsWith("### "))
                {
                    var p = new Paragraph { Margin = new Thickness(0, 10, 0, 4), FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = accentBrush };
                    AppendFormattedInlines(p.Inlines, trimmed.Substring(4), codeBgBrush, primaryBrush);
                    doc.Blocks.Add(p);
                    continue;
                }

                if (trimmed.StartsWith("## "))
                {
                    var p = new Paragraph { Margin = new Thickness(0, 12, 0, 5), FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = primaryBrush };
                    AppendFormattedInlines(p.Inlines, trimmed.Substring(3), codeBgBrush, primaryBrush);
                    doc.Blocks.Add(p);
                    continue;
                }

                if (trimmed.StartsWith("# "))
                {
                    var p = new Paragraph { Margin = new Thickness(0, 14, 0, 6), FontSize = 19, FontWeight = FontWeights.Bold, Foreground = primaryBrush };
                    AppendFormattedInlines(p.Inlines, trimmed.Substring(2), codeBgBrush, primaryBrush);
                    doc.Blocks.Add(p);
                    continue;
                }

                if (trimmed.StartsWith("* ") || trimmed.StartsWith("- "))
                {
                    int leadingSpaces = rawLine.Length - rawLine.TrimStart(' ').Length;
                    double leftMargin = 14 + Math.Min(leadingSpaces, 8) * 6;
                    var p = new Paragraph { Margin = new Thickness(leftMargin, 2, 0, 3), LineHeight = 20 };
                    p.Inlines.Add(new Run("• ") { Foreground = accentBrush, FontWeight = FontWeights.Bold });
                    AppendFormattedInlines(p.Inlines, trimmed.Substring(2), codeBgBrush, primaryBrush);
                    doc.Blocks.Add(p);
                    continue;
                }

                var para = new Paragraph { Margin = new Thickness(0, 3, 0, 6), LineHeight = 20 };
                AppendFormattedInlines(para.Inlines, rawLine, codeBgBrush, primaryBrush);
                doc.Blocks.Add(para);
            }

            NoteMarkdownViewer.Document = doc;
        }

        private static readonly Regex MarkdownInlineRegex = new Regex(
            @"(\*\*[^*]+\*\*|`[^`]+`|\*[^*]+\*)",
            RegexOptions.Compiled);

        private static void AppendFormattedInlines(InlineCollection inlines, string text, Brush codeBgBrush, Brush codeFgBrush)
        {
            int lastIndex = 0;
            foreach (Match m in MarkdownInlineRegex.Matches(text))
            {
                if (m.Index > lastIndex)
                {
                    inlines.Add(new Run(text.Substring(lastIndex, m.Index - lastIndex)));
                }

                string token = m.Value;
                if (token.StartsWith("**") && token.EndsWith("**") && token.Length > 4)
                {
                    inlines.Add(new Bold(new Run(token.Substring(2, token.Length - 4))));
                }
                else if (token.StartsWith("`") && token.EndsWith("`") && token.Length > 2)
                {
                    inlines.Add(new Run($" {token.Substring(1, token.Length - 2)} ")
                    {
                        FontFamily = new FontFamily("Consolas"),
                        FontSize = 12,
                        Background = codeBgBrush,
                        Foreground = codeFgBrush
                    });
                }
                else if (token.StartsWith("*") && token.EndsWith("*") && token.Length > 2)
                {
                    inlines.Add(new Italic(new Run(token.Substring(1, token.Length - 2))));
                }
                else
                {
                    inlines.Add(new Run(token));
                }

                lastIndex = m.Index + m.Length;
            }

            if (lastIndex < text.Length)
            {
                inlines.Add(new Run(text.Substring(lastIndex)));
            }
        }

        private void NoteTitleBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                NoteContentBox?.Focus();
                Keyboard.Focus(NoteContentBox);
            }
        }

        private void NoteEditor_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isSwitchingNote || VM == null) return;
            if (sender is not TextBox tb || !tb.IsKeyboardFocusWithin) return;
            if (NotesList.SelectedItem is not NoteItem currentNote) return;

            _dirtyNote = currentNote;
            UpdateNoteStats();
            if (SaveStatusText != null)
            {
                SaveStatusText.Text = "Saving...";
            }
            _autoSaveTimer.Stop();
            _autoSaveTimer.Start();
        }

        private void NoteEditor_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            FlushPendingSave();
        }

        private void AutoSaveTimer_Tick(object? sender, EventArgs e)
        {
            FlushPendingSave();
        }

        private void FlushPendingSave()
        {
            _autoSaveTimer.Stop();
            if (_dirtyNote == null || VM == null) return;

            var noteToSave = _dirtyNote;
            _dirtyNote = null;

            try
            {
                VM.UpdateNoteCommand.Execute(noteToSave);
                if (SaveStatusText != null)
                {
                    SaveStatusText.Text = "Saved";
                }
            }
            catch (Exception ex)
            {
                if (SaveStatusText != null)
                {
                    SaveStatusText.Text = "Save failed";
                }
                System.Diagnostics.Debug.WriteLine($"Failed to auto-save note: {ex.Message}");
            }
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

            FlushPendingSave();

            var note = new NoteItem
            {
                Title = "Untitled Note",
                Content = string.Empty,
                CreatedAt = DateTime.Now,
                IsPinned = false
            };

            try
            {
                if (_isPreviewMode)
                {
                    _isPreviewMode = false;
                    ApplyEditorMode();
                }

                VM.AddNoteCommand.Execute(note);
                RefreshNotesView(preferredSelection: note);
                if (NotesList.SelectedItem != null)
                {
                    NotesList.ScrollIntoView(NotesList.SelectedItem);
                }

                Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
                {
                    if (NoteTitleBox != null)
                    {
                        NoteTitleBox.Focus();
                        Keyboard.Focus(NoteTitleBox);
                        NoteTitleBox.SelectAll();
                    }
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to add note: {ex.Message}");
            }
        }

        private void DeleteNoteButton_Click(object sender, RoutedEventArgs e)
        {
            if (VM == null) return;
            var note = ResolveNote(sender);
            if (note == null) return;

            var dlg = new DeleteConfirmDialog(note.Title, "note") { Owner = Window.GetWindow(this) };
            if (dlg.ShowDialog() == true)
            {
                if (ReferenceEquals(_dirtyNote, note))
                {
                    _dirtyNote = null;
                    _autoSaveTimer.Stop();
                }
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
