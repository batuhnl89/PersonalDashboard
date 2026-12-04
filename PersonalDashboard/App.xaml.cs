using System.Windows;
using PersonalDashboard.Services;

namespace PersonalDashboard
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            ThemeService.LoadAndApplySavedTheme();
        }
    }
}
