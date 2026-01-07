using System.Windows;
using System.IO;
using System.Text;

namespace dnet_cs_gh;

/// <summary>
/// Manages application themes and settings persistence.
/// </summary>
public static class ThemeManager
{
    private static string SettingsPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "PocketSheetCalculator",
        "settings.txt");

    public static string CurrentTheme { get; private set; } = "Light";
    public static int CurrentFontSize { get; private set; } = 14;

    static ThemeManager()
    {
        LoadSettings();
    }

    public static void LoadSettings()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var lines = File.ReadAllLines(SettingsPath, Encoding.UTF8);
                foreach (var line in lines)
                {
                    if (line.StartsWith("Theme:"))
                    {
                        CurrentTheme = line.Substring("Theme:".Length).Trim();
                    }
                    else if (line.StartsWith("FontSize:"))
                    {
                        if (int.TryParse(line.Substring("FontSize:".Length).Trim(), out var size))
                        {
                            CurrentFontSize = size;
                        }
                    }
                }
            }
        }
        catch
        {
            // Use defaults if loading fails
        }
    }

    public static void SaveSettings(string theme, int fontSize)
    {
        try
        {
            var appDataPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "PocketSheetCalculator");
            Directory.CreateDirectory(appDataPath);

            var lines = new[]
            {
                $"Theme:{theme}",
                $"FontSize:{fontSize}"
            };

            File.WriteAllLines(SettingsPath, lines, Encoding.UTF8);
            CurrentTheme = theme;
            CurrentFontSize = fontSize;
        }
        catch
        {
            // Silently fail
        }
    }

    public static void ApplyTheme(string theme)
    {
        var uri = theme == "Dark"
            ? new Uri("/DarkTheme.xaml", UriKind.Relative)
            : new Uri("/LightTheme.xaml", UriKind.Relative);

        try
        {
            var theme_dict = Application.LoadComponent(uri) as ResourceDictionary;
            if (theme_dict != null)
            {
                var mergedDictionaries = Application.Current.Resources.MergedDictionaries;
                
                // Remove old theme
                var oldTheme = mergedDictionaries.FirstOrDefault(d => 
                    d.Source?.OriginalString.EndsWith("Theme.xaml") ?? false);
                
                if (oldTheme != null)
                {
                    mergedDictionaries.Remove(oldTheme);
                }
                
                // Add new theme
                mergedDictionaries.Add(theme_dict);
                CurrentTheme = theme;
            }
        }
        catch
        {
            // Theme application failed, keep current theme
        }
    }
}
