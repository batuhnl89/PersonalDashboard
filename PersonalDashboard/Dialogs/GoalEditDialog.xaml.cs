using System;
using System.Windows;
using System.Windows.Controls;
using PersonalDashboard.Models;

namespace PersonalDashboard.Dialogs
{
    public partial class GoalEditDialog : Window
    {
        private readonly GoalItem _originalGoal;
        private readonly GoalItem _editGoal;

        public GoalItem Goal => _originalGoal;

        public GoalEditDialog(GoalItem goal)
        {
            InitializeComponent();
            _originalGoal = goal;
            _editGoal = new GoalItem
            {
                Id = goal.Id,
                Title = goal.Title,
                Description = goal.Description,
                DueDate = goal.DueDate,
                Progress = goal.Progress,
                Status = goal.Status,
                ProgressMode = goal.ProgressMode,
                IsCompleted = goal.IsCompleted
            };
            DataContext = _editGoal;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_editGoal.Title))
            {
                ErrorText.Text = "Title is required.";
                ErrorText.Visibility = Visibility.Visible;
                return;
            }

            if (_editGoal.Progress < 0 || _editGoal.Progress > 100)
            {
                ErrorText.Text = "Progress must be 0-100.";
                ErrorText.Visibility = Visibility.Visible;
                return;
            }

            _originalGoal.Title = _editGoal.Title;
            _originalGoal.Description = _editGoal.Description;
            _originalGoal.DueDate = _editGoal.DueDate;
            _originalGoal.Progress = _editGoal.Progress;

            ErrorText.Visibility = Visibility.Collapsed;
            try { DialogResult = true; } catch (InvalidOperationException) { Close(); }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            try { DialogResult = false; } catch (InvalidOperationException) { Close(); }
        }
    }
}
