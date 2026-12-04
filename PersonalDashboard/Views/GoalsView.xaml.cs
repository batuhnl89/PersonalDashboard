using System;
using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.EntityFrameworkCore;
using PersonalDashboard.Data;
using PersonalDashboard.Dialogs;
using PersonalDashboard.Models;
using PersonalDashboard.ViewModels;

namespace PersonalDashboard.Views
{
    public partial class GoalsView : UserControl
    {
        private readonly CollectionViewSource _goalsViewSource = new CollectionViewSource();
        private readonly CollectionViewSource _linkedTasksViewSource = new CollectionViewSource();
        private string _goalFilter = "All";
        private MainViewModel? _subscribedVm;

        public GoalsView()
        {
            InitializeComponent();
            Loaded += GoalsView_Loaded;
            Unloaded += GoalsView_Unloaded;
        }

        private MainViewModel? VM => DataContext as MainViewModel;

        private void GoalsView_Loaded(object sender, RoutedEventArgs e)
        {
            UnsubscribeEvents();

            if (VM != null)
            {
                _goalsViewSource.Source = VM.Goals;
                _goalsViewSource.Filter += GoalsViewSource_Filter;
                if (FindName("GoalsItemsControl") is ItemsControl ic) ic.ItemsSource = _goalsViewSource.View;
                SortByComboBox.SelectedIndex = 0;

                _linkedTasksViewSource.Source = VM.AllTasks;
                _linkedTasksViewSource.Filter += LinkedTasksViewSource_Filter;
                if (FindName("LinkedTasksItemsControl") is ItemsControl lic) lic.ItemsSource = _linkedTasksViewSource.View;

                if (VM.Goals.Count > 0 && VM.SelectedGoal == null)
                {
                    foreach (var g in VM.Goals) g.IsSelected = false;
                    VM.Goals[0].IsSelected = true;
                    VM.SelectedGoal = VM.Goals[0];
                    _linkedTasksViewSource.View?.Refresh();
                }

                _subscribedVm = VM;
                _subscribedVm.Goals.CollectionChanged += Goals_CollectionChanged;
                _subscribedVm.AllTasks.CollectionChanged += AllTasks_CollectionChanged;
                _subscribedVm.PropertyChanged += VM_PropertyChanged;
            }
        }

        private void GoalsView_Unloaded(object sender, RoutedEventArgs e)
        {
            CloseMilestonePopup();
            UnsubscribeEvents();
        }

        private void UnsubscribeEvents()
        {
            _goalsViewSource.Filter -= GoalsViewSource_Filter;
            _linkedTasksViewSource.Filter -= LinkedTasksViewSource_Filter;

            if (_subscribedVm != null)
            {
                _subscribedVm.Goals.CollectionChanged -= Goals_CollectionChanged;
                _subscribedVm.AllTasks.CollectionChanged -= AllTasks_CollectionChanged;
                _subscribedVm.PropertyChanged -= VM_PropertyChanged;
                _subscribedVm = null;
            }
        }

        private void Goals_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            _goalsViewSource.View?.Refresh();
        }

        private void AllTasks_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            _linkedTasksViewSource.View?.Refresh();
        }

        private void VM_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
        {
            if (args.PropertyName == nameof(MainViewModel.SelectedGoal))
            {
                _linkedTasksViewSource.View?.Refresh();
                CloseMilestonePopup();
                _expandedMilestone = null;
                _expandedMilestoneGrid = null;
            }
        }

        private void GoalsViewSource_Filter(object sender, FilterEventArgs e)
        {
            if (e.Item is not GoalItem g) { e.Accepted = false; return; }
            bool accepted = (VM?.GoalFilter ?? "All") switch
            {
                "Active" => !(g.IsCompleted || g.Progress >= 100),
                "Completed" => g.IsCompleted || g.Progress >= 100,
                "Overdue" => !(g.IsCompleted || g.Progress >= 100) && g.DueDate.HasValue && g.DueDate.Value.Date < DateTime.Today,
                _ => true
            };
            e.Accepted = accepted;
        }

        private void LinkedTasksViewSource_Filter(object sender, FilterEventArgs e)
        {
            if (e.Item is not TaskItem t) { e.Accepted = false; return; }
            if (VM?.SelectedGoal == null) { e.Accepted = false; return; }
            e.Accepted = t.GoalId == VM.SelectedGoal.Id;
        }

        private void FilterButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string filter)
            {
                _goalFilter = filter;
                if (VM != null) VM.GoalFilter = filter;
                _goalsViewSource.View.Refresh();
            }
        }

        private void SortByComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SortByComboBox.SelectedItem is ComboBoxItem item)
            {
                var view = _goalsViewSource.View as System.ComponentModel.ICollectionView;
                if (view == null) return;
                view.SortDescriptions.Clear();
                string selected = item.Content?.ToString() ?? "Due Date";
                if (selected == "Due Date")
                {
                    view.SortDescriptions.Add(new System.ComponentModel.SortDescription("DueDateSort", System.ComponentModel.ListSortDirection.Ascending));
                }
                else if (selected == "Progress")
                {
                    view.SortDescriptions.Add(new System.ComponentModel.SortDescription("Progress", System.ComponentModel.ListSortDirection.Descending));
                }
                else if (selected == "Name (A-Z)")
                {
                    view.SortDescriptions.Add(new System.ComponentModel.SortDescription("Title", System.ComponentModel.ListSortDirection.Ascending));
                }
                view.Refresh();
            }
        }

        private void ProgressModeRadioButton_Checked(object sender, RoutedEventArgs e)
        {
            if (VM?.SelectedGoal == null) return;
            var rb = sender as RadioButton;
            if (rb?.Tag is string tag && Enum.TryParse<GoalProgressMode>(tag, out var mode))
            {
                VM.SelectedGoal.ProgressMode = mode;
                try
                {
                    using var db = new AppDbContext();
                    db.Goals.Update(VM.SelectedGoal);
                    db.SaveChanges();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Failed to persist progress mode: {ex.Message}");
                }
                VM.UpdateAutomaticGoalProgress();
            }
        }

        private void AddMilestoneButton_Click(object sender, RoutedEventArgs e)
        {
            if (VM?.SelectedGoal == null) return;
            var m = new MilestoneItem { GoalId = VM.SelectedGoal.Id, Type = MilestoneType.Checklist, SortOrder = VM.SelectedGoal.Milestones.Count, CreatedAt = DateTime.Now, Title = "New Milestone" };
            var dlg = new MilestoneEditDialog(m) { Owner = Window.GetWindow(this) };
            if (dlg.ShowDialog() == true)
            {
                VM.AddMilestoneCommand.Execute(m);
            }
        }

        private void EditMilestoneButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is MilestoneItem m)
            {
                var dlg = new MilestoneEditDialog(m) { Owner = Window.GetWindow(this) };
                if (dlg.ShowDialog() == true)
                {
                    VM?.UpdateMilestoneCommand.Execute(m);
                }
            }
        }

        private void DeleteMilestoneButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not MilestoneItem milestone) return;
            var dlg = new DeleteConfirmDialog(milestone.Title, "milestone") { Owner = Window.GetWindow(this) };
            if (dlg.ShowDialog() != true) return;
            if (ReferenceEquals(milestone, _expandedMilestone))
            {
                _expandedMilestone = null;
                _expandedMilestoneGrid = null;
                CloseMilestonePopup();
            }
            VM?.DeleteMilestoneCommand.Execute(milestone);
        }

        private DispatcherTimer _msTooltipTimer;
        private DispatcherTimer _msPopupMonitorTimer;
        private FrameworkElement _msTooltipTarget;
        private Popup _msTooltipPopup;
        private DateTime? _msOutsideSince;
        private MilestoneItem? _expandedMilestone;
        private FrameworkElement? _expandedMilestoneGrid;

        private void MilestoneCard_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (e.Source is Button) return;
            if (e.Source is CheckBox || e.Source is TextBox) return;
            if (sender is not FrameworkElement element) return;
            if (element.DataContext is not MilestoneItem milestone) return;

            if (ReferenceEquals(milestone, _expandedMilestone))
            {
                _expandedMilestone = null;
                _expandedMilestoneGrid = null;
                if (element.Parent is Grid rowRoot && rowRoot.Children.Count > 1 && rowRoot.Children[1] is Border placeholder)
                    placeholder.Visibility = Visibility.Collapsed;
                return;
            }

            if (_expandedMilestoneGrid != null)
                SetMilestoneExpandedGrid(_expandedMilestoneGrid, false);

            _expandedMilestone = milestone;
            _expandedMilestoneGrid = element;
            SetMilestoneExpandedGrid(element, true);
        }

        private static void SetMilestoneExpandedGrid(FrameworkElement element, bool expanded)
        {
            if (element.Parent is not Grid rowRoot || rowRoot.Children.Count < 2) return;
            if (rowRoot.Children[1] is not Border placeholder) return;
            placeholder.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
        }

        private void ShowAddChecklistItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button showBtn || showBtn.Parent is not Grid container || container.Children.Count < 2) return;
            if (container.Children[1] is not StackPanel inputPanel) return;

            showBtn.Visibility = Visibility.Collapsed;
            inputPanel.Visibility = Visibility.Visible;

            var textBox = FindVisualChild<TextBox>(inputPanel);
            if (textBox != null)
            {
                textBox.Text = string.Empty;
                textBox.Focus();
                Keyboard.Focus(textBox);
            }
        }

        private void CancelAddChecklistItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is DependencyObject dep)
            {
                CloseChecklistInputPanel(dep);
            }
        }

        private void ChecklistItemInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (sender is not TextBox textBox || textBox.Tag is not MilestoneItem milestone) return;

            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                SubmitChecklistItem(textBox, milestone);
            }
            else if (e.Key == Key.Escape)
            {
                e.Handled = true;
                CloseChecklistInputPanel(textBox);
            }
        }

        private void AddChecklistItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not MilestoneItem milestone) return;
            SubmitChecklistItem(btn, milestone);
        }

        private void SubmitChecklistItem(DependencyObject sourceInPanel, MilestoneItem milestone)
        {
            var inputPanel = FindAncestor<StackPanel>(sourceInPanel);
            var textBox = inputPanel != null ? FindVisualChild<TextBox>(inputPanel) : null;
            string? text = textBox?.Text?.Trim();
            if (string.IsNullOrWhiteSpace(text)) return;

            VM?.AddChecklistItemCommand.Execute(new ChecklistItem { MilestoneId = milestone.Id, Text = text, CreatedAt = DateTime.Now });
            CloseChecklistInputPanel(sourceInPanel);
        }

        private static void CloseChecklistInputPanel(DependencyObject sourceInPanel)
        {
            var inputPanel = sourceInPanel as StackPanel ?? FindAncestor<StackPanel>(sourceInPanel);
            if (inputPanel?.Parent is not Grid container || container.Children.Count < 2) return;

            var textBox = FindVisualChild<TextBox>(inputPanel);
            if (textBox != null)
            {
                textBox.Text = string.Empty;
            }

            inputPanel.Visibility = Visibility.Collapsed;
            if (container.Children[0] is UIElement showBtn)
            {
                showBtn.Visibility = Visibility.Visible;
            }
        }

        private static T? FindAncestor<T>(DependencyObject current) where T : DependencyObject
        {
            var parent = VisualTreeHelper.GetParent(current);
            while (parent != null)
            {
                if (parent is T typed) return typed;
                parent = VisualTreeHelper.GetParent(parent);
            }
            return null;
        }

        private void DeleteChecklistItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is ChecklistItem item)
            {
                VM?.DeleteChecklistItemCommand.Execute(item);
            }
        }

        private void MilestoneMinusButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not MilestoneItem milestone) return;
            VM?.MilestoneMinusCommand.Execute(milestone);
        }

        private void MilestonePlusButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not MilestoneItem milestone) return;
            VM?.MilestonePlusCommand.Execute(milestone);
        }

        private void MilestoneSetProgressButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not MilestoneItem milestone) return;
            var parent = btn.Parent as DependencyObject;
            var textBox = parent != null ? FindVisualChild<TextBox>(parent) : null;
            if (textBox is not TextBox typedTextBox) return;
            string? text = typedTextBox.Text?.Trim();
            if (!int.TryParse(text, out int value)) return;
            if (milestone.TargetValue <= 0) return;
            if (value < 0) return;
            if (value > milestone.TargetValue) value = milestone.TargetValue;
            VM?.MilestoneSetProgressCommand.Execute(new MilestoneCorrectionRequest { MilestoneId = milestone.Id, NewValue = value });
        }

        private void ChecklistItem_Completed(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox cb && cb.DataContext is ChecklistItem item)
            {
                item.IsCompleted = cb.IsChecked ?? false;
                VM?.ToggleChecklistItemCommand.Execute(item);
            }
        }

        private void SimpleMilestoneCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            if (sender is not CheckBox cb || cb.DataContext is not MilestoneItem milestone) return;
            if (milestone.Type != MilestoneType.Simple) return;

            bool isChecked = cb.IsChecked ?? false;
            if (milestone.IsCompleted == isChecked) return;

            if (isChecked)
                VM?.CompleteMilestoneCommand.Execute(milestone);
            else
                VM?.ReopenMilestoneCommand.Execute(milestone);
        }

        private static T? FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            if (parent is T typed) return typed;
            int childCount = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < childCount; i++)
            {
                var result = FindVisualChild<T>(VisualTreeHelper.GetChild(parent, i));
                if (result != null) return result;
            }
            return null;
        }

        private static Popup FindMilestoneTooltipPopup(FrameworkElement element)
        {
            var current = element;
            while (current != null)
            {
                var popup = current.FindName("MilestoneTooltipPopup") as Popup;
                if (popup != null) return popup;
                current = current.Parent as FrameworkElement;
            }
            return null;
        }

        private void MilestoneTitle_MouseEnter(object sender, MouseEventArgs e)
        {
            if (sender is not FrameworkElement fe) return;
            var popup = FindMilestoneTooltipPopup(fe);
            if (popup == null) return;

            if (_msTooltipTarget == fe && popup.IsOpen)
                return;

            CloseMilestonePopup();

            _msTooltipTarget = fe;
            _msTooltipPopup = popup;

            _msTooltipTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(2000) };
            _msTooltipTimer.Tick += (s, _) =>
            {
                _msTooltipTimer.Stop();
                if (_msTooltipTarget != fe || !fe.IsMouseOver)
                    return;
                popup.DataContext = fe.DataContext;
                popup.IsOpen = true;
                StartMilestonePopupMonitoring();
            };
            _msTooltipTimer.Start();
        }

        private void MilestoneTitle_MouseLeave(object sender, MouseEventArgs e)
        {
            _msTooltipTimer?.Stop();
        }

        private void StartMilestonePopupMonitoring()
        {
            _msPopupMonitorTimer?.Stop();
            _msOutsideSince = null;

            _msPopupMonitorTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
            _msPopupMonitorTimer.Tick += (s, _) =>
            {
                if (_msTooltipPopup == null || !_msTooltipPopup.IsOpen)
                {
                    CloseMilestonePopup();
                    return;
                }

                bool overMilestone = _msTooltipTarget?.IsMouseOver == true;
                bool overPopup = _msTooltipPopup.Child?.IsMouseOver == true;

                bool dragging = false;
                if (Mouse.Captured is DependencyObject captured && _msTooltipPopup.Child is DependencyObject popupChild)
                    dragging = IsDescendantOrSelf(captured, popupChild);

                if (overMilestone || overPopup || dragging)
                {
                    _msOutsideSince = null;
                    return;
                }

                _msOutsideSince ??= DateTime.UtcNow;
                if ((DateTime.UtcNow - _msOutsideSince.Value).TotalMilliseconds >= 250)
                    CloseMilestonePopup();
            };
            _msPopupMonitorTimer.Start();
        }

        private void CloseMilestonePopup()
        {
            _msTooltipTimer?.Stop();
            _msPopupMonitorTimer?.Stop();
            if (_msTooltipPopup != null) _msTooltipPopup.IsOpen = false;
            _msTooltipPopup = null;
            _msTooltipTarget = null;
            _msOutsideSince = null;
        }

        private static bool IsDescendantOrSelf(DependencyObject element, DependencyObject ancestor)
        {
            while (element != null)
            {
                if (ReferenceEquals(element, ancestor)) return true;
                if (element is Visual || element is System.Windows.Media.Media3D.Visual3D)
                    element = VisualTreeHelper.GetParent(element);
                else break;
            }
            return false;
        }

        private void NewGoalButton_Click(object sender, RoutedEventArgs e)
        {
            if (VM == null) return;
            var goal = new GoalItem { Progress = 0, Status = "ON TRACK" };
            var dlg = new GoalEditDialog(goal) { Owner = Window.GetWindow(this) };
            if (dlg.ShowDialog() == true)
            {
                VM.Goals.Add(goal);
                using var db = new AppDbContext();
                db.Goals.Add(goal);
                db.SaveChanges();
            }
        }

        private void EditGoalButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is GoalItem goal)
            {
                var dlg = new GoalEditDialog(goal) { Owner = Window.GetWindow(this) };
                if (dlg.ShowDialog() == true)
                {
                    using var db = new AppDbContext();
                    db.Goals.Update(goal);
                    db.SaveChanges();
                }
            }
        }

        private void DeleteGoalButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is GoalItem goal)
            {
                var dlg = new DeleteConfirmDialog(goal.Title, "goal") { Owner = Window.GetWindow(this) };
                if (dlg.ShowDialog() == true)
                {
                    foreach (var t in VM!.AllTasks.Where(t => t.GoalId == goal.Id))
                    {
                        t.GoalId = null;
                        try
                        {
                            using var db = new AppDbContext();
                            db.Database.ExecuteSqlRaw("UPDATE Tasks SET GoalId = NULL WHERE Id = {0};", t.Id);
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"Failed to unlink task {t.Id}: {ex.Message}");
                        }
                        VM.DetachTask(t);
                    }
                    VM.Goals.Remove(goal);
                    try
                    {
                        using var db2 = new AppDbContext();
                        db2.Database.ExecuteSqlRaw("DELETE FROM Goals WHERE Id = {0};", goal.Id);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Failed to delete goal {goal.Id}: {ex.Message}");
                    }
                    VM.DetachGoalGraph(goal);
                    if (VM.SelectedGoal == goal)
                    {
                        VM.SelectedGoal = VM.Goals.FirstOrDefault();
                        if (VM.SelectedGoal != null) VM.SelectedGoal.IsSelected = true;
                    }
                }
            }
        }
    }
}
