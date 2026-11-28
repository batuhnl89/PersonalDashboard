using System;
using System.Windows;
using System.Windows.Controls;
using PersonalDashboard.Models;

namespace PersonalDashboard.Dialogs
{
    public partial class MilestoneEditDialog : Window
    {
        private readonly MilestoneItem _originalMilestone;
        private readonly MilestoneItem _editMilestone;

        public MilestoneItem Milestone => _originalMilestone;

        public MilestoneEditDialog(MilestoneItem milestone)
        {
            InitializeComponent();
            _originalMilestone = milestone;
            _editMilestone = new MilestoneItem
            {
                Id = milestone.Id,
                GoalId = milestone.GoalId,
                Title = milestone.Title,
                Description = milestone.Description,
                Type = milestone.Type,
                TargetValue = milestone.TargetValue,
                CurrentValue = milestone.CurrentValue,
                Unit = milestone.Unit,
                DueDate = milestone.DueDate,
                IsCompleted = milestone.IsCompleted,
                SortOrder = milestone.SortOrder,
                CreatedAt = milestone.CreatedAt,
                CompletedAt = milestone.CompletedAt
            };
            DataContext = _editMilestone;
            TypeBox.ItemsSource = Enum.GetValues(typeof(MilestoneType));
            UpdateNumericFieldsVisibility();
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_editMilestone.Title))
            {
                ErrorText.Text = "Title is required.";
                ErrorText.Visibility = Visibility.Visible;
                return;
            }

            if (_editMilestone.Type == MilestoneType.Numeric && _editMilestone.TargetValue <= 0)
            {
                ErrorText.Text = "Target value must be greater than zero.";
                ErrorText.Visibility = Visibility.Visible;
                return;
            }

            _originalMilestone.Title = _editMilestone.Title;
            _originalMilestone.Description = _editMilestone.Description;
            _originalMilestone.Type = _editMilestone.Type;
            _originalMilestone.TargetValue = _editMilestone.TargetValue;
            _originalMilestone.Unit = _editMilestone.Unit;
            _originalMilestone.DueDate = _editMilestone.DueDate;

            ErrorText.Visibility = Visibility.Collapsed;
            try { DialogResult = true; } catch (InvalidOperationException) { Close(); }
        }

        private void TypeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateNumericFieldsVisibility();
        }

        private void UpdateNumericFieldsVisibility()
        {
            if (NumericFields == null) return;
            NumericFields.Visibility = (_editMilestone.Type == MilestoneType.Numeric) ? Visibility.Visible : Visibility.Collapsed;
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            try { DialogResult = false; } catch (InvalidOperationException) { Close(); }
        }
    }
}
