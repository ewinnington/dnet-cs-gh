using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.IO;
using System.Text;

namespace dnet_cs_gh;

/// <summary>
/// Manages application themes and settings persistence.
/// </summary>
public static class ThemeManager
{
    // Windows API for dark title bar
    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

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
            ? new Uri("/src/Themes/DarkTheme.xaml", UriKind.Relative)
            : new Uri("/src/Themes/LightTheme.xaml", UriKind.Relative);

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

            // Apply dark title bar to all windows
            ApplyTitleBarThemeToAllWindows(theme == "Dark");
        }
        catch
        {
            // Theme application failed, keep current theme
        }
    }

    /// <summary>
    /// Applies dark or light title bar to a specific window.
    /// </summary>
    public static void ApplyTitleBarTheme(Window window, bool isDark)
    {
        try
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd != IntPtr.Zero)
            {
                int useDarkMode = isDark ? 1 : 0;
                DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref useDarkMode, sizeof(int));
            }
        }
        catch
        {
            // Ignore errors - this is Windows 10 1903+ only
        }
    }

    /// <summary>
    /// Applies title bar theme to all open windows.
    /// </summary>
    private static void ApplyTitleBarThemeToAllWindows(bool isDark)
    {
        foreach (Window window in Application.Current.Windows)
        {
            ApplyTitleBarTheme(window, isDark);
        }
    }
}
