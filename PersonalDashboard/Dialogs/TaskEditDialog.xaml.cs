using System;
using System.Windows;
using System.Windows.Controls;
using PersonalDashboard.Models;
using PersonalDashboard.ViewModels;

namespace PersonalDashboard.Dialogs
{
    public partial class TaskEditDialog : Window
    {
        private readonly TaskItem _originalTask;
        private readonly TaskItem _editTask;
        private readonly MainViewModel? _vm;

        public TaskItem Task => _originalTask;

        public TaskEditDialog(TaskItem task, MainViewModel? vm = null)
        {
            InitializeComponent();
            _originalTask = task;
            _editTask = new TaskItem
            {
                Id = task.Id,
                Title = task.Title,
                Project = task.Project,
                Description = task.Description,
                Priority = task.Priority,
                GoalId = task.GoalId,
                DueDate = task.DueDate,
                IsCompleted = task.IsCompleted,
                IsUrgent = task.IsUrgent
            };
            DataContext = _editTask;
            _vm = vm;
            PriorityBox.ItemsSource = Enum.GetValues(typeof(TaskPriority));

            GoalBox.Items.Clear();
            GoalBox.Items.Add(new GoalOption { Id = null, Title = "None" });
            if (_vm != null)
            {
                foreach (var g in _vm.Goals)
                {
                    GoalBox.Items.Add(new GoalOption { Id = g.Id, Title = g.Title });
                }
            }
            GoalOption? selected = null;
            foreach (GoalOption o in GoalBox.Items)
            {
                if (o.Id == _editTask.GoalId) { selected = o; break; }
            }
            GoalBox.SelectedItem = selected ?? GoalBox.Items[0];
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_editTask.Title))
            {
                ErrorText.Text = "Title is required.";
                ErrorText.Visibility = Visibility.Visible;
                return;
            }

            bool isNewOrDateChanged = _originalTask.Id == 0 || _editTask.DueDate?.Date != _originalTask.DueDate?.Date;
            if (isNewOrDateChanged && _editTask.DueDate.HasValue && _editTask.DueDate.Value.Date < DateTime.Today)
            {
                ErrorText.Text = "Due date cannot be in the past.";
                ErrorText.Visibility = Visibility.Visible;
                return;
            }

            if (GoalBox.SelectedItem is GoalOption opt)
            {
                _editTask.GoalId = opt.Id;
            }

            _originalTask.Title = _editTask.Title;
            _originalTask.Description = _editTask.Description;
            _originalTask.DueDate = _editTask.DueDate;
            _originalTask.Priority = _editTask.Priority;
            _originalTask.GoalId = _editTask.GoalId;

            ErrorText.Visibility = Visibility.Collapsed;
            try { DialogResult = true; } catch (InvalidOperationException) { Close(); }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            try { DialogResult = false; } catch (InvalidOperationException) { Close(); }
        }
    }

    public class GoalOption
    {
        public int? Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public override string ToString() => Title;
    }
}
