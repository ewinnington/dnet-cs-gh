# WPF Light/Dark Theme Implementation Guide

This document explains the challenges of implementing dark mode in WPF applications, particularly for menu controls, and the solution used in this application.

## 1. The Problem with WPF Menu Styling

WPF's default menu controls (`Menu`, `MenuItem`, `ContextMenu`) are notoriously difficult to style for dark mode. This is due to several factors:

### Hardcoded Templates
The default `MenuItem` control template contains a `Popup` element for dropdown menus. This popup has hardcoded background colors that ignore standard style setters like `Background` and `Foreground`.

### System Colors
WPF menus internally reference `SystemColors` (e.g., `SystemColors.MenuBrushKey`, `SystemColors.MenuTextBrushKey`). While you can override these in a `ResourceDictionary`, the overrides often don't propagate to popup elements because they're rendered in a separate visual tree.

### Four MenuItem Roles
`MenuItem` has four distinct visual states based on its `Role` property:
- **TopLevelHeader**: Items in the menu bar that have submenus (File, Edit, View)
- **TopLevelItem**: Items in the menu bar without submenus
- **SubmenuHeader**: Items in a dropdown that have nested submenus (e.g., "Recent Files >")
- **SubmenuItem**: Regular items in a dropdown (New, Open, Save)

Each role uses a different `ControlTemplate`, and all four must be overridden for complete dark mode support.

### Popup Visual Tree Isolation
Menu dropdowns render in a `Popup`, which creates a separate visual tree. Styles defined at the window or application level may not apply correctly to elements inside popups.

## 2. Possible Solutions

### Option A: Simple Style Setters (Incomplete)
```xml
<Style TargetType="MenuItem">
    <Setter Property="Background" Value="#2D2D2D"/>
    <Setter Property="Foreground" Value="#E0E0E0"/>
</Style>
```
**Result**: Only affects the menu bar items. Dropdown backgrounds remain light gray because the `Popup` border has hardcoded colors in the default template.

### Option B: SystemColors Override (Unreliable)
```xml
<SolidColorBrush x:Key="{x:Static SystemColors.MenuBrushKey}" Color="#2D2D2D"/>
<SolidColorBrush x:Key="{x:Static SystemColors.MenuTextBrushKey}" Color="#E0E0E0"/>
```
**Result**: Inconsistent. Works in some scenarios but not others, depending on Windows version and theme settings. The popup may still ignore these overrides.

### Option C: Third-Party Theme Libraries
Libraries like MahApps.Metro, MaterialDesignInXAML, or HandyControl provide pre-built dark themes with fully templated controls.

**Pros**: Complete solution, well-tested, professional appearance  
**Cons**: Large dependency, may conflict with custom styling, learning curve

### Option D: Full ControlTemplate Override (Chosen Solution)
Override all four `MenuItem` role templates using WPF's special template keys:
- `MenuItem.TopLevelHeaderTemplateKey`
- `MenuItem.TopLevelItemTemplateKey`
- `MenuItem.SubmenuHeaderTemplateKey`
- `MenuItem.SubmenuItemTemplateKey`

**Pros**: Complete control, no dependencies, works reliably  
**Cons**: Verbose XAML, must maintain templates for both light and dark themes

## 3. Solution Implemented in This Application

We chose **Option D** - full `ControlTemplate` overrides for both themes.

### Implementation Details

Each theme file (`LightTheme.xaml` and `DarkTheme.xaml`) contains four `ControlTemplate` definitions that WPF automatically applies based on the `MenuItem.Role` property.

#### Key Template Structure

```xml
<!-- TopLevelHeader: Menu bar items with dropdowns -->
<ControlTemplate x:Key="{x:Static MenuItem.TopLevelHeaderTemplateKey}" TargetType="MenuItem">
    <Border x:Name="Border" Background="Transparent">
        <Grid>
            <ContentPresenter Margin="6,3" ContentSource="Header" RecognizesAccessKey="True"/>
            <Popup x:Name="PART_Popup" AllowsTransparency="True" Focusable="False"
                   IsOpen="{Binding IsSubmenuOpen, RelativeSource={RelativeSource TemplatedParent}}"
                   Placement="Bottom" PopupAnimation="Fade">
                <!-- THIS IS THE KEY: Explicit background color on the popup border -->
                <Border Background="#2D2D2D" BorderBrush="#3F3F3F" BorderThickness="1">
                    <StackPanel IsItemsHost="True" KeyboardNavigation.DirectionalNavigation="Cycle"/>
                </Border>
            </Popup>
        </Grid>
    </Border>
    <ControlTemplate.Triggers>
        <Trigger Property="IsHighlighted" Value="True">
            <Setter TargetName="Border" Property="Background" Value="#3E3E3E"/>
        </Trigger>
    </ControlTemplate.Triggers>
</ControlTemplate>
```

#### Critical Elements

1. **Popup Border Background**: The dropdown background color is set directly on the `Border` inside the `Popup`, not via style inheritance.

2. **StackPanel vs ScrollViewer**: We use `StackPanel IsItemsHost="True"` instead of `ScrollViewer` to avoid scroll arrow buttons that would need additional styling.

3. **Highlight Triggers**: Each template includes triggers for `IsHighlighted` to provide hover feedback.

4. **Submenu Arrow**: The `SubmenuHeaderTemplateKey` template includes a `Path` element for the ">" arrow indicator.

### File Structure

```
├── LightTheme.xaml    # Light theme colors + 4 MenuItem templates
├── DarkTheme.xaml     # Dark theme colors + 4 MenuItem templates  
└── ThemeManager.cs    # Theme switching logic + dark title bar API
```

### Theme Switching

The `ThemeManager` class handles runtime theme switching:

```csharp
public static void ApplyTheme(string theme)
{
    var uri = theme == "Dark"
        ? new Uri("/DarkTheme.xaml", UriKind.Relative)
        : new Uri("/LightTheme.xaml", UriKind.Relative);

    var themeDict = Application.LoadComponent(uri) as ResourceDictionary;
    
    // Remove old theme, add new theme
    var mergedDictionaries = Application.Current.Resources.MergedDictionaries;
    var oldTheme = mergedDictionaries.FirstOrDefault(d => 
        d.Source?.OriginalString.EndsWith("Theme.xaml") ?? false);
    if (oldTheme != null) mergedDictionaries.Remove(oldTheme);
    mergedDictionaries.Add(themeDict);
}
```

### Dark Title Bar (Windows 10/11)

For a complete dark mode experience, we also apply dark title bars using the Windows DWM API:

```csharp
[DllImport("dwmapi.dll", PreserveSig = true)]
private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

public static void ApplyTitleBarTheme(Window window, bool isDark)
{
    var hwnd = new WindowInteropHelper(window).Handle;
    if (hwnd != IntPtr.Zero)
    {
        int useDarkMode = isDark ? 1 : 0;
        DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref useDarkMode, sizeof(int));
    }
}
```

This must be called after the window handle is created (in the `Loaded` event).

## 4. ComboBox Dark Mode Styling

Like menus, `ComboBox` controls require full template overrides for proper dark mode. The ComboBox has three parts that need styling:

### ComboBox Structure
1. **ToggleButton**: The main clickable area with dropdown arrow
2. **ContentPresenter**: Displays the selected item
3. **Popup**: The dropdown list container

### Implementation

```xml
<!-- ComboBox ToggleButton Template -->
<ControlTemplate x:Key="ComboBoxToggleButton" TargetType="ToggleButton">
    <Grid>
        <Grid.ColumnDefinitions>
            <ColumnDefinition/>
            <ColumnDefinition Width="20"/>
        </Grid.ColumnDefinitions>
        <Border x:Name="Border" Grid.ColumnSpan="2" Background="#3C3C3C" 
                BorderBrush="#3F3F3F" BorderThickness="1" CornerRadius="2"/>
        <Path x:Name="Arrow" Grid.Column="1" Fill="#E0E0E0" 
              HorizontalAlignment="Center" VerticalAlignment="Center" 
              Data="M0,0 L4,4 L8,0 Z"/>
    </Grid>
</ControlTemplate>

<!-- ComboBox Template -->
<Style TargetType="ComboBox">
    <Setter Property="Foreground" Value="#E0E0E0"/>
    <Setter Property="Template">
        <Setter.Value>
            <ControlTemplate TargetType="ComboBox">
                <Grid>
                    <ToggleButton Template="{StaticResource ComboBoxToggleButton}"
                                  IsChecked="{Binding IsDropDownOpen, Mode=TwoWay, 
                                              RelativeSource={RelativeSource TemplatedParent}}"/>
                    <ContentPresenter Content="{TemplateBinding SelectionBoxItem}" Margin="6,3,23,3">
                        <ContentPresenter.Resources>
                            <!-- Force TextBlock foreground inside ContentPresenter -->
                            <Style TargetType="TextBlock">
                                <Setter Property="Foreground" Value="#E0E0E0"/>
                            </Style>
                        </ContentPresenter.Resources>
                    </ContentPresenter>
                    <Popup IsOpen="{TemplateBinding IsDropDownOpen}" Placement="Bottom">
                        <Border Background="#2D2D2D" BorderBrush="#3F3F3F" BorderThickness="1">
                            <StackPanel IsItemsHost="True"/>
                        </Border>
                    </Popup>
                </Grid>
            </ControlTemplate>
        </Setter.Value>
    </Setter>
</Style>
```

### Key Challenge: ContentPresenter TextBlock

The most subtle issue is that `ComboBoxItem` content gets wrapped in a `TextBlock` by WPF. Setting `Foreground` on the ComboBox or ContentPresenter doesn't affect this auto-generated TextBlock. The solution is to define a `TextBlock` style inside `ContentPresenter.Resources`.

## 5. Known Limitations

1. **MessageBox**: System message boxes (`MessageBox.Show()`) always use system theme colors and cannot be styled. This is expected Windows behavior.

2. **File Dialogs**: `OpenFileDialog` and `SaveFileDialog` are Windows common dialogs and follow system theme, not application theme. This is expected Windows behavior.

3. **Scroll Arrows**: If menus have many items requiring scrolling, the scroll arrows would need additional styling. We avoided this by using `StackPanel` instead of `ScrollViewer`.

## 6. References

- [WPF MenuItem ControlTemplate Documentation](https://docs.microsoft.com/en-us/dotnet/desktop/wpf/controls/menu-styles-and-templates)
- [DWMWA_USE_IMMERSIVE_DARK_MODE](https://docs.microsoft.com/en-us/windows/win32/api/dwmapi/ne-dwmapi-dwmwindowattribute)
- [WPF Popup Class](https://docs.microsoft.com/en-us/dotnet/api/system.windows.controls.primitives.popup)
