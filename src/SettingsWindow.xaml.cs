using System.Windows;

namespace dnet_cs_gh;

public partial class SettingsWindow : Window
{
    public int SettingsFontSize { get; private set; }
    public string Theme { get; private set; } = "Light";

    public SettingsWindow(int currentFontSize, string currentTheme)
    {
        InitializeComponent();
        SettingsFontSize = currentFontSize;
        Theme = currentTheme;

        FontSizeSlider.Value = currentFontSize;
        FontSizeLabel.Text = currentFontSize.ToString();
        ThemeComboBox.SelectedIndex = currentTheme == "Dark" ? 1 : 0;

        FontSizeSlider.ValueChanged += FontSizeSlider_ValueChanged;
        Loaded += (s, e) => ThemeManager.ApplyTitleBarTheme(this, ThemeManager.CurrentTheme == "Dark");
    }

    private void FontSizeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        FontSizeLabel.Text = ((int)e.NewValue).ToString();
    }

    private void OK_Click(object sender, RoutedEventArgs e)
    {
        SettingsFontSize = (int)FontSizeSlider.Value;
        Theme = ThemeComboBox.SelectedIndex == 0 ? "Light" : "Dark";
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
