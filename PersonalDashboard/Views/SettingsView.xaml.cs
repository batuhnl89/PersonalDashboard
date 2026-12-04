using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Data.Sqlite;
using PersonalDashboard.Services;
using PersonalDashboard.ViewModels;

namespace PersonalDashboard.Views
{
    public partial class SettingsView : UserControl
    {
        private bool _isInitializingTheme;

        public SettingsView()
        {
            InitializeComponent();
            Loaded += SettingsView_Loaded;
        }

        private MainViewModel? VM => DataContext as MainViewModel;

        private static string GetDataFolder()
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "PersonalDashboard");
            Directory.CreateDirectory(folder);
            return folder;
        }

        private static string GetDbPath() => Path.Combine(GetDataFolder(), "PersonalDashboard.db");

        private void SettingsView_Loaded(object sender, RoutedEventArgs e)
        {
            DbPathText.Text = GetDbPath();
            SettingsStatusText.Visibility = Visibility.Collapsed;

            _isInitializingTheme = true;
            try
            {
                string current = ThemeService.CurrentTheme;
                ThemeRoseDarkRadio.IsChecked = current == ThemeService.RoseDark;
                ThemeDarkRadio.IsChecked = current == ThemeService.Dark;
                ThemeLightRadio.IsChecked = current == ThemeService.Light;
            }
            finally
            {
                _isInitializingTheme = false;
            }
        }

        private void ThemeRadio_Checked(object sender, RoutedEventArgs e)
        {
            if (_isInitializingTheme) return;
            if (sender is RadioButton rb && rb.Tag is string themeName)
            {
                ThemeService.ApplyTheme(themeName, save: true);
                ShowStatus($"Theme switched to {(themeName == ThemeService.RoseDark ? "Rose Dark" : themeName)}.");
            }
        }

        private void ShowStatus(string message, bool isError = false)
        {
            SettingsStatusText.Text = message;
            SettingsStatusText.SetResourceReference(
                TextBlock.ForegroundProperty,
                isError ? "Brush.RedText" : "Brush.SlateText");
            SettingsStatusText.Visibility = Visibility.Visible;
        }

        private void ApplyGreetingButton_Click(object sender, RoutedEventArgs e)
        {
            if (VM == null) return;
            VM.Greeting = CustomGreetingBox.Text?.Trim() ?? string.Empty;
            ShowStatus("Greeting updated.");
        }

        private void ResetGreetingButton_Click(object sender, RoutedEventArgs e)
        {
            if (VM == null) return;
            CustomGreetingBox.Text = string.Empty;
            VM.Greeting = string.Empty;
            ShowStatus("Greeting reset to automatic.");
        }

        private void BackupDatabaseButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string sourceDb = GetDbPath();
                if (!File.Exists(sourceDb))
                {
                    ShowStatus("Database file not found.", isError: true);
                    return;
                }

                string backupDir = Path.Combine(GetDataFolder(), "Backups");
                Directory.CreateDirectory(backupDir);
                string backupFile = Path.Combine(backupDir, $"PersonalDashboard_{DateTime.Now:yyyyMMdd_HHmmss}.db");

                using (var src = new SqliteConnection($"Data Source={sourceDb}"))
                using (var dst = new SqliteConnection($"Data Source={backupFile}"))
                {
                    src.Open();
                    dst.Open();
                    src.BackupDatabase(dst);
                }

                ShowStatus($"Backup saved to: {backupFile}");
            }
            catch (Exception ex)
            {
                ShowStatus($"Backup failed: {ex.Message}", isError: true);
            }
        }

        private void ExportNotesButton_Click(object sender, RoutedEventArgs e)
        {
            if (VM == null) return;
            try
            {
                string exportDir = Path.Combine(GetDataFolder(), $"NotesExport_{DateTime.Now:yyyyMMdd_HHmmss}");
                Directory.CreateDirectory(exportDir);

                int count = 0;
                foreach (var note in VM.Notes)
                {
                    string safeName = MakeSafeFileName(string.IsNullOrWhiteSpace(note.Title) ? $"Note_{note.Id}" : note.Title);
                    string filePath = Path.Combine(exportDir, $"{safeName}_{note.Id}.md");
                    var sb = new StringBuilder();
                    sb.AppendLine($"# {note.Title}");
                    sb.AppendLine();
                    sb.Append(note.Content ?? string.Empty);
                    File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(false));
                    count++;
                }

                ShowStatus($"Exported {count} note(s) to: {exportDir}");
            }
            catch (Exception ex)
            {
                ShowStatus($"Export failed: {ex.Message}", isError: true);
            }
        }

        private void OpenDataFolderButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = GetDataFolder(),
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                ShowStatus($"Could not open folder: {ex.Message}", isError: true);
            }
        }

        private static string MakeSafeFileName(string name)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder(name.Length);
            foreach (char c in name.Trim())
            {
                sb.Append(Array.IndexOf(invalid, c) >= 0 ? '_' : c);
            }
            string result = sb.ToString().Trim('_');
            return string.IsNullOrWhiteSpace(result) ? "Note" : result;
        }
    }
}
