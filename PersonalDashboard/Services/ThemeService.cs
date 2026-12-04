using System;
using System.IO;
using System.Windows;

namespace PersonalDashboard.Services
{
    public static class ThemeService
    {
        public const string RoseDark = "RoseDark";
        public const string Dark = "Dark";
        public const string Light = "Light";

        public static string CurrentTheme { get; private set; } = RoseDark;

        public static event Action<string>? ThemeChanged;

        private static string GetThemeFilePath()
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "PersonalDashboard");
            Directory.CreateDirectory(folder);
            return Path.Combine(folder, "theme.txt");
        }

        public static string NormalizeThemeName(string? themeName)
        {
            if (string.Equals(themeName, Dark, StringComparison.OrdinalIgnoreCase))
                return Dark;
            if (string.Equals(themeName, Light, StringComparison.OrdinalIgnoreCase))
                return Light;
            return RoseDark;
        }

        public static string LoadSavedThemeName()
        {
            try
            {
                string path = GetThemeFilePath();
                if (File.Exists(path))
                {
                    return NormalizeThemeName(File.ReadAllText(path).Trim());
                }
            }
            catch
            {
            }

            return RoseDark;
        }

        public static void LoadAndApplySavedTheme()
        {
            ApplyTheme(LoadSavedThemeName(), save: false);
        }

        public static void ApplyTheme(string themeName, bool save = true)
        {
            string normalized = NormalizeThemeName(themeName);
            CurrentTheme = normalized;

            if (Application.Current != null)
            {
                var uri = new Uri($"Themes/Theme.{normalized}.xaml", UriKind.Relative);
                var newDict = new ResourceDictionary { Source = uri };
                var merged = Application.Current.Resources.MergedDictionaries;

                int themeIndex = -1;
                for (int i = 0; i < merged.Count; i++)
                {
                    string src = merged[i].Source?.OriginalString ?? string.Empty;
                    if (src.Contains("Themes/Theme.", StringComparison.OrdinalIgnoreCase) ||
                        src.Contains("Themes/Palette.xaml", StringComparison.OrdinalIgnoreCase))
                    {
                        themeIndex = i;
                        break;
                    }
                }

                if (themeIndex >= 0)
                {
                    merged[themeIndex] = newDict;
                }
                else
                {
                    merged.Insert(0, newDict);
                }
            }

            if (save)
            {
                try
                {
                    File.WriteAllText(GetThemeFilePath(), normalized);
                }
                catch
                {
                }
            }

            ThemeChanged?.Invoke(normalized);
        }
    }
}
