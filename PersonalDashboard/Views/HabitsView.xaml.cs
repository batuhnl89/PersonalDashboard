using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PersonalDashboard.Dialogs;
using PersonalDashboard.Models;
using PersonalDashboard.ViewModels;

namespace PersonalDashboard.Views
{
    public partial class HabitsView : UserControl
    {
        private MainViewModel? VM => DataContext as MainViewModel;
        private Window? _attachedWindow;

        public HabitsView()
        {
            InitializeComponent();
        }

        private void HeatmapDaySquare_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (VM == null) return;
            if (sender is FrameworkElement element && element.Tag is HabitHeatmapDay heatmapDay)
            {
                VM.LoadHeatmapDayDetails(heatmapDay.Date);
                HeatmapDayPopup.PlacementTarget = element;
                HeatmapDayPopup.IsOpen = true;
                e.Handled = true;
            }
        }

        private void HeatmapDayPopup_Opened(object sender, EventArgs e)
        {
            HeatmapPopupRoot.Focus();
            _attachedWindow = Window.GetWindow(this);
            if (_attachedWindow != null)
            {
                _attachedWindow.PreviewKeyDown -= Window_PreviewKeyDown;
                _attachedWindow.PreviewKeyDown += Window_PreviewKeyDown;
            }
        }

        private void HeatmapDayPopup_Closed(object sender, EventArgs e)
        {
            if (_attachedWindow != null)
            {
                _attachedWindow.PreviewKeyDown -= Window_PreviewKeyDown;
                _attachedWindow = null;
            }
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && HeatmapDayPopup.IsOpen)
            {
                HeatmapDayPopup.IsOpen = false;
                e.Handled = true;
            }
        }

        private void HabitsView_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && HeatmapDayPopup.IsOpen)
            {
                HeatmapDayPopup.IsOpen = false;
                e.Handled = true;
            }
        }

        private void NewHabitButton_Click(object sender, RoutedEventArgs e)
        {
            if (VM == null) return;

            var newHabit = new HabitItem
            {
                TargetThisWeek = 7
            };

            var dialog = new HabitEditDialog(newHabit, isNew: true)
            {
                Owner = Window.GetWindow(this)
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    if (VM.AddHabitCommand.CanExecute(newHabit))
                    {
                        VM.AddHabitCommand.Execute(newHabit);
                    }
                    else
                    {
                        VM.AddHabit(newHabit);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Failed to create habit: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void EditHabitButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement element && element.Tag is HabitItem habit)
            {
                EditHabit(habit);
            }
        }

        private void DeleteHabitButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement element && element.Tag is HabitItem habit)
            {
                DeleteHabit(habit);
            }
        }

        private void EditHabit(HabitItem habit)
        {
            if (VM == null || habit == null) return;

            string prevTitle = habit.Title;
            int prevTarget = habit.TargetThisWeek;

            var dialog = new HabitEditDialog(habit, isNew: false)
            {
                Owner = Window.GetWindow(this)
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    if (VM.UpdateHabitCommand.CanExecute(habit))
                    {
                        VM.UpdateHabitCommand.Execute(habit);
                    }
                    else
                    {
                        VM.UpdateHabit(habit);
                    }
                }
                catch (Exception ex)
                {
                    habit.Title = prevTitle;
                    habit.TargetThisWeek = prevTarget;
                    MessageBox.Show($"Failed to update habit: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void DeleteHabit(HabitItem habit)
        {
            if (VM == null || habit == null) return;

            string displayTitle = string.IsNullOrWhiteSpace(habit.Title) ? "Untitled Habit" : habit.Title;
            var confirm = new DeleteConfirmDialog(displayTitle, "habit")
            {
                Owner = Window.GetWindow(this)
            };

            if (confirm.ShowDialog() == true)
            {
                try
                {
                    if (VM.DeleteHabitCommand.CanExecute(habit))
                    {
                        VM.DeleteHabitCommand.Execute(habit);
                    }
                    else
                    {
                        VM.DeleteHabit(habit);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Failed to delete habit: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}
