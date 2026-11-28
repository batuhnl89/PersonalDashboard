using System.Windows;
using System.Windows.Input;

namespace PersonalDashboard.Helpers
{
    public static class WindowChromeHelper
    {
        public static readonly DependencyProperty EnableDialogChromeProperty =
            DependencyProperty.RegisterAttached(
                "EnableDialogChrome",
                typeof(bool),
                typeof(WindowChromeHelper),
                new PropertyMetadata(false, OnEnableDialogChromeChanged));

        public static bool GetEnableDialogChrome(DependencyObject obj)
        {
            return (bool)obj.GetValue(EnableDialogChromeProperty);
        }

        public static void SetEnableDialogChrome(DependencyObject obj, bool value)
        {
            obj.SetValue(EnableDialogChromeProperty, value);
        }

        private static void OnEnableDialogChromeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is Window window && e.NewValue is bool enabled && enabled)
            {
                window.CommandBindings.Add(new CommandBinding(
                    SystemCommands.MinimizeWindowCommand,
                    (s, args) => SystemCommands.MinimizeWindow(window)));

                window.CommandBindings.Add(new CommandBinding(
                    SystemCommands.MaximizeWindowCommand,
                    (s, args) => SystemCommands.MaximizeWindow(window)));

                window.CommandBindings.Add(new CommandBinding(
                    SystemCommands.RestoreWindowCommand,
                    (s, args) => SystemCommands.RestoreWindow(window)));

                window.CommandBindings.Add(new CommandBinding(
                    SystemCommands.CloseWindowCommand,
                    (s, args) => SystemCommands.CloseWindow(window)));
            }
        }
    }
}
