using System.Windows;
using System.Windows.Input;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using PersonalDashboard.Data;
using PersonalDashboard.Dialogs;
using PersonalDashboard.Models;
using PersonalDashboard.ViewModels;

namespace PersonalDashboard.Views
{
    public partial class TasksView : UserControl
    {
        public TasksView()
        {
            InitializeComponent();
            Unloaded += (s, e) => CloseTaskPopup();
        }

        private MainViewModel VM => (MainViewModel)DataContext;

        private void NewTaskButton_Click(object sender, RoutedEventArgs e)
        {
            var dueDate = VM.SelectedDate < DateTime.Today ? DateTime.Today : VM.SelectedDate;
            var task = new TaskItem { DueDate = dueDate, Priority = TaskPriority.Medium };
            var dlg = new TaskEditDialog(task, VM) { Owner = Window.GetWindow(this) };
            if (dlg.ShowDialog() == true)
            {
                VM.AllTasks.Add(task);
                using var db = new AppDbContext();
                db.Tasks.Add(task);
                db.SaveChanges();
                VM.RefreshWeeklyPlanner();
            }
        }

        private DispatcherTimer _tooltipTimer;
        private DispatcherTimer _popupMonitorTimer;

        private FrameworkElement _tooltipTarget;
        private Popup _tooltipPopup;

        private DateTime? _outsideSince;

        private void TaskText_MouseEnter(object sender, MouseEventArgs e)
        {
            if (sender is not FrameworkElement fe)
                return;

            if (fe.FindName("TaskTooltipPopup") is not Popup popup)
                return;

            var titleTb = fe.FindName("TaskTitleTextBlock") as TextBlock ?? FindTextBlock(fe, 14);
            var descTb = fe.FindName("TaskDescTextBlock") as TextBlock ?? FindTextBlock(fe, 12);

            bool titleTruncated =
                titleTb != null && IsTruncated(titleTb, 2);

            bool descTruncated =
                descTb != null && IsTruncated(descTb, 3);

            if (!titleTruncated && !descTruncated)
                return;

            if (_tooltipTarget == fe && popup.IsOpen)
                return;

            CloseTaskPopup();

            _tooltipTarget = fe;
            _tooltipPopup = popup;

            _tooltipTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(2000)
            };

            _tooltipTimer.Tick += (s, args) =>
            {
                _tooltipTimer.Stop();

                if (_tooltipTarget != fe || !fe.IsMouseOver)
                    return;

                popup.DataContext = fe.DataContext;
                popup.IsOpen = true;

                StartPopupMonitoring();
            };

            _tooltipTimer.Start();
        }

        private void TaskText_MouseLeave(object sender, MouseEventArgs e)
        {
            _tooltipTimer?.Stop();
        }

        private void StartPopupMonitoring()
        {
            _popupMonitorTimer?.Stop();
            _outsideSince = null;

            _popupMonitorTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(100)
            };

            _popupMonitorTimer.Tick += (s, e) =>
            {
                if (_tooltipPopup == null || !_tooltipPopup.IsOpen)
                {
                    CloseTaskPopup();
                    return;
                }

                bool overTask = _tooltipTarget?.IsMouseOver == true;

                bool overPopup =
                    _tooltipPopup.Child?.IsMouseOver == true;

                bool draggingPopupControl = false;

                if (Mouse.Captured is DependencyObject captured &&
                    _tooltipPopup.Child is DependencyObject popupChild)
                {
                    draggingPopupControl =
                        IsDescendantOrSelf(captured, popupChild);
                }

                if (overTask || overPopup || draggingPopupControl)
                {
                    _outsideSince = null;
                    return;
                }

                _outsideSince ??= DateTime.UtcNow;

                if ((DateTime.UtcNow - _outsideSince.Value)
                    .TotalMilliseconds >= 250)
                {
                    CloseTaskPopup();
                }
            };

            _popupMonitorTimer.Start();
        }

        private static bool IsDescendantOrSelf(
            DependencyObject element,
            DependencyObject ancestor)
        {
            while (element != null)
            {
                if (ReferenceEquals(element, ancestor))
                    return true;

                if (element is Visual ||
                    element is System.Windows.Media.Media3D.Visual3D)
                {
                    element = VisualTreeHelper.GetParent(element);
                }
                else
                {
                    break;
                }
            }

            return false;
        }

        private void CloseTaskPopup()
        {
            _tooltipTimer?.Stop();
            _popupMonitorTimer?.Stop();

            if (_tooltipPopup != null)
                _tooltipPopup.IsOpen = false;

            _tooltipPopup = null;
            _tooltipTarget = null;
            _outsideSince = null;
        }

        private static TextBlock FindTextBlock(
            DependencyObject parent,
            double fontSize)
        {
            for (int i = 0;
                 i < VisualTreeHelper.GetChildrenCount(parent);
                 i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);

                if (child is TextBlock tb &&
                    Math.Abs(tb.FontSize - fontSize) < 0.1)
                    return tb;

                var found = FindTextBlock(child, fontSize);

                if (found != null)
                    return found;
            }

            return null;
        }

        private static bool IsTruncated(TextBlock tb, int maxLines)
        {
            if (tb == null || string.IsNullOrWhiteSpace(tb.Text) || tb.ActualWidth <= 0)
                return false;

            var ft = new FormattedText(
                tb.Text,
                System.Globalization.CultureInfo.CurrentCulture,
                tb.FlowDirection,
                new Typeface(
                    tb.FontFamily,
                    tb.FontStyle,
                    tb.FontWeight,
                    tb.FontStretch),
                tb.FontSize,
                Brushes.Black,
                VisualTreeHelper.GetDpi(tb).PixelsPerDip
            );

            ft.MaxTextWidth = tb.ActualWidth;

            double lineSpacing = tb.FontFamily?.LineSpacing > 0 ? tb.FontFamily.LineSpacing : 1.33;
            double lineHeight = tb.FontSize * lineSpacing;
            double threshold = lineHeight * maxLines + 1.0;

            if (ft.Height > threshold)
                return true;

            if (ft.MinWidth > tb.ActualWidth + 0.5)
                return true;

            return false;
        }

        private void DeleteTaskButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is TaskItem task)
            {
                var dlg = new DeleteConfirmDialog(task.Title, "task") { Owner = Window.GetWindow(this) };
                if (dlg.ShowDialog() == true)
                {
                    VM.DeleteTaskCommand.Execute(task);
                }
            }
        }

        private void EditTaskButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is TaskItem task)
            {
                var dlg = new TaskEditDialog(task, VM) { Owner = Window.GetWindow(this) };
                if (dlg.ShowDialog() == true)
                {
                    using var db = new AppDbContext();
                    db.Tasks.Update(task);
                    db.SaveChanges();
                    VM.RefreshWeeklyPlanner();
                }
            }
        }

        private void TaskStatusFilter_Checked(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm && sender is RadioButton rb && rb.Tag is string filter)
            {
                vm.TaskStatusFilter = filter;
            }
        }

        private void QuickAddTaskBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                SubmitQuickAddTask();
                e.Handled = true;
            }
        }

        private void QuickAddTaskButton_Click(object sender, RoutedEventArgs e)
        {
            SubmitQuickAddTask();
        }

        private void SubmitQuickAddTask()
        {
            if (DataContext is not MainViewModel vm)
                return;

            string title = QuickAddTaskBox.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(title))
                return;

            var dueDate = vm.SelectedDate < DateTime.Today ? DateTime.Today : vm.SelectedDate;
            var task = new TaskItem
            {
                Title = title,
                DueDate = dueDate,
                Priority = TaskPriority.Medium
            };

            using (var db = new AppDbContext())
            {
                db.Tasks.Add(task);
                db.SaveChanges();
            }

            vm.AllTasks.Add(task);
            vm.RefreshWeeklyPlanner();
            QuickAddTaskBox.Text = string.Empty;
        }
    }
}
