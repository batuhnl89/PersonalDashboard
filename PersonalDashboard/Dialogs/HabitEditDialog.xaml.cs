using System;
using System.Windows;
using PersonalDashboard.Models;

namespace PersonalDashboard.Dialogs
{
    public partial class HabitEditDialog : Window
    {
        private readonly HabitItem _originalHabit;
        private readonly HabitItem _editHabit;

        public HabitItem Habit => _originalHabit;

        public HabitEditDialog(HabitItem habit, bool isNew = false)
        {
            InitializeComponent();
            _originalHabit = habit ?? throw new ArgumentNullException(nameof(habit));
            int initialTarget = habit.TargetThisWeek > 0 ? habit.TargetThisWeek : 7;
            _editHabit = new HabitItem
            {
                Id = habit.Id,
                Title = habit.Title,
                TargetThisWeek = initialTarget,
                CompletedThisWeek = habit.CompletedThisWeek,
                IsCompletedToday = habit.IsCompletedToday
            };

            Title = isNew ? "New Habit" : "Edit Habit";
            HeaderText.Text = isNew ? "New Habit" : "Edit Habit";
            DataContext = _editHabit;
            TargetBox.Text = initialTarget.ToString();
            Loaded += (s, e) => TitleBox.Focus();
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_editHabit.Title))
            {
                ErrorText.Text = "Title is required.";
                ErrorText.Visibility = Visibility.Visible;
                return;
            }

            if (!int.TryParse(TargetBox.Text?.Trim(), out int target) || target < 1 || target > 7)
            {
                ErrorText.Text = "Weekly target must be a number between 1 and 7.";
                ErrorText.Visibility = Visibility.Visible;
                return;
            }

            _editHabit.TargetThisWeek = target;
            _originalHabit.Title = _editHabit.Title.Trim();
            _originalHabit.TargetThisWeek = _editHabit.TargetThisWeek;

            ErrorText.Visibility = Visibility.Collapsed;
            try { DialogResult = true; } catch (InvalidOperationException) { Close(); }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            try { DialogResult = false; } catch (InvalidOperationException) { Close(); }
        }
    }
}
