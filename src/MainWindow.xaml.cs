using Microsoft.Win32;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace dnet_cs_gh;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly SymbolicCalculator _calculator = new();
    private string? _currentFilePath;
    private bool _isDirty = false;
    private readonly DispatcherTimer _autoSaveTimer;
    private readonly List<string> _recentFiles = new();
    private const int MaxRecentFiles = 10;

    // Commands for keyboard shortcuts
    public ICommand EvaluateCommand { get; }
    public ICommand ClearCommand { get; }
    public ICommand OpenCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand NewCommand { get; }

    public MainWindow()
    {
        InitializeComponent();
        
        // Initialize commands
        EvaluateCommand = new RelayCommand(_ => Evaluate_Click(this, new RoutedEventArgs()));
        ClearCommand = new RelayCommand(_ => Clear_Click(this, new RoutedEventArgs()));
        OpenCommand = new RelayCommand(_ => Open_Click(this, new RoutedEventArgs()));
        SaveCommand = new RelayCommand(_ => Save_Click(this, new RoutedEventArgs()));
        NewCommand = new RelayCommand(_ => New_Click(this, new RoutedEventArgs()));
        
        // Apply saved theme
        ThemeManager.ApplyTheme(ThemeManager.CurrentTheme);
        EditorTextBox.FontSize = ThemeManager.CurrentFontSize;
        
        // Set up auto-save timer (every 60 seconds)
        _autoSaveTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(60)
        };
        _autoSaveTimer.Tick += AutoSave_Tick;
        _autoSaveTimer.Start();
        
        LoadRecentFiles();
        UpdateRecentFilesMenu();
        UpdateThemeMenuCheckmark();
        UpdateTitle();
        UpdateStatusBar();
        
        // Enable undo/redo
        EditorTextBox.Focus();
        
        // Apply dark title bar after window handle is created
        Loaded += (s, e) => ThemeManager.ApplyTitleBarTheme(this, ThemeManager.CurrentTheme == "Dark");
    }

    private void New_Click(object sender, RoutedEventArgs e)
    {
        if (!PromptSaveIfNeeded()) return;

        SyntaxHighlighter.SetText(EditorTextBox, "");
        _currentFilePath = null;
        _isDirty = false;
        UpdateTitle();
        UpdateStatusBar();
    }

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        if (!PromptSaveIfNeeded()) return;

        var openFileDialog = new OpenFileDialog
        {
            Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*",
            Title = "Open Sheet"
        };

        if (openFileDialog.ShowDialog() == true)
        {
            LoadFile(openFileDialog.FileName);
        }
    }

    private void LoadFile(string filePath)
    {
        try
        {
            var content = File.ReadAllText(filePath, Encoding.UTF8);
            SyntaxHighlighter.SetText(EditorTextBox, content);
            _currentFilePath = filePath;
            _isDirty = false;
            AddRecentFile(filePath);
            UpdateTitle();
            UpdateStatusBar();
            StatusText.Text = $"Opened: {Path.GetFileName(filePath)}";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error opening file: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (_currentFilePath != null)
        {
            SaveToFile(_currentFilePath);
        }
        else
        {
            PerformSaveAs();
        }
    }

    private void SaveAs_Click(object sender, RoutedEventArgs e)
    {
        PerformSaveAs();
    }

    private void PerformSaveAs()
    {
        var saveFileDialog = new SaveFileDialog
        {
            Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*",
            Title = "Save Sheet"
        };

        if (saveFileDialog.ShowDialog() == true)
        {
            SaveToFile(saveFileDialog.FileName);
            _currentFilePath = saveFileDialog.FileName;
            AddRecentFile(saveFileDialog.FileName);
            UpdateTitle();
            UpdateStatusBar();
        }
    }

    private void SaveToFile(string filePath)
    {
        try
        {
            var content = SyntaxHighlighter.GetText(EditorTextBox);
            File.WriteAllText(filePath, content, Encoding.UTF8);
            _isDirty = false;
            UpdateTitle();
            UpdateStatusBar();
            StatusText.Text = $"Saved: {Path.GetFileName(filePath)}";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error saving file: {ex.Message}", "Error", 
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Quit_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!PromptSaveIfNeeded())
        {
            e.Cancel = true;
        }
    }

    private bool PromptSaveIfNeeded()
    {
        if (!_isDirty) return true;

        var result = MessageBox.Show(
            "Do you want to save changes before closing?",
            "Unsaved Changes",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Question);

        return result switch
        {
            MessageBoxResult.Yes => SaveAndCheckSuccess(),
            MessageBoxResult.No => true,
            _ => false
        };
    }

    private bool SaveAndCheckSuccess()
    {
        if (_currentFilePath != null)
        {
            SaveToFile(_currentFilePath);
            return !_isDirty; // Success if no longer dirty
        }
        else
        {
            var saveFileDialog = new SaveFileDialog
            {
                Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*",
                Title = "Save Sheet"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                SaveToFile(saveFileDialog.FileName);
                _currentFilePath = saveFileDialog.FileName;
                AddRecentFile(saveFileDialog.FileName);
                UpdateTitle();
                return !_isDirty;
            }
            return false;
        }
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        var content = SyntaxHighlighter.GetText(EditorTextBox);
        var cleared = _calculator.ClearResults(content);
        SyntaxHighlighter.SetText(EditorTextBox, cleared);
        StatusText.Text = "Results cleared";
    }

    private void Evaluate_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var content = SyntaxHighlighter.GetText(EditorTextBox);
            var result = _calculator.EvaluateSheet(content);
            SyntaxHighlighter.SetText(EditorTextBox, result);
            UpdateVariableCount();
            StatusText.Text = "Evaluation complete";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error evaluating: {ex.Message}", "Evaluation Error", 
                MessageBoxButton.OK, MessageBoxImage.Error);
            StatusText.Text = "Evaluation failed";
        }
    }

    private void EditorTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        // Guard against calls during initialization
        if (FileStatusText == null) return;
        
        _isDirty = true;
        UpdateTitle();
        UpdateStatusBar();
    }

    private void UpdateTitle()
    {
        var fileName = _currentFilePath != null
            ? Path.GetFileName(_currentFilePath)
            : "Untitled";
        var modifiedMarker = _isDirty ? "*" : "";
        Title = $"Pocket Sheet Calculator - {fileName}{modifiedMarker}";
    }

    private void UpdateStatusBar()
    {
        if (FileStatusText == null) return;
        FileStatusText.Text = _isDirty ? "Modified" : "Saved";
    }

    private void UpdateVariableCount()
    {
        var count = _calculator.GetVariableCount();
        VariableCountText.Text = $"Variables: {count}";
    }

    private void AutoSave_Tick(object? sender, EventArgs e)
    {
        if (_isDirty && _currentFilePath != null)
        {
            try
            {
                var autoSavePath = _currentFilePath + ".autosave";
                var content = SyntaxHighlighter.GetText(EditorTextBox);
                File.WriteAllText(autoSavePath, content, Encoding.UTF8);
                StatusText.Text = "Auto-saved";
            }
            catch
            {
                // Silently fail auto-save
            }
        }
    }

    private void LoadRecentFiles()
    {
        try
        {
            var appDataPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "PocketSheetCalculator");
            var recentFilesPath = Path.Combine(appDataPath, "recent.txt");

            if (File.Exists(recentFilesPath))
            {
                var lines = File.ReadAllLines(recentFilesPath, Encoding.UTF8);
                _recentFiles.Clear();
                foreach (var line in lines.Take(MaxRecentFiles))
                {
                    if (File.Exists(line))
                    {
                        _recentFiles.Add(line);
                    }
                }
            }
        }
        catch
        {
            // Ignore errors loading recent files
        }
    }

    private void SaveRecentFiles()
    {
        try
        {
            var appDataPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "PocketSheetCalculator");
            Directory.CreateDirectory(appDataPath);
            var recentFilesPath = Path.Combine(appDataPath, "recent.txt");
            File.WriteAllLines(recentFilesPath, _recentFiles, Encoding.UTF8);
        }
        catch
        {
            // Ignore errors saving recent files
        }
    }

    private void AddRecentFile(string filePath)
    {
        _recentFiles.Remove(filePath);
        _recentFiles.Insert(0, filePath);
        while (_recentFiles.Count > MaxRecentFiles)
        {
            _recentFiles.RemoveAt(_recentFiles.Count - 1);
        }
        SaveRecentFiles();
        UpdateRecentFilesMenu();
    }

    private void UpdateRecentFilesMenu()
    {
        RecentFilesMenu.Items.Clear();

        if (_recentFiles.Count == 0)
        {
            var emptyItem = new MenuItem
            {
                Header = "(No recent files)",
                IsEnabled = false
            };
            RecentFilesMenu.Items.Add(emptyItem);
        }
        else
        {
            for (int i = 0; i < _recentFiles.Count; i++)
            {
                var filePath = _recentFiles[i];
                var menuItem = new MenuItem
                {
                    Header = $"_{i + 1} {Path.GetFileName(filePath)}",
                    Tag = filePath,
                    ToolTip = filePath
                };
                menuItem.Click += RecentFile_Click;
                RecentFilesMenu.Items.Add(menuItem);
            }
        }
    }

    private void RecentFile_Click(object sender, RoutedEventArgs e)
    {
        if (!PromptSaveIfNeeded()) return;

        if (sender is MenuItem menuItem && menuItem.Tag is string filePath)
        {
            if (File.Exists(filePath))
            {
                LoadFile(filePath);
            }
            else
            {
                MessageBox.Show($"File not found: {filePath}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                _recentFiles.Remove(filePath);
                SaveRecentFiles();
                UpdateRecentFilesMenu();
            }
        }
    }

    private void Find_Click(object sender, RoutedEventArgs e)
    {
        var findWindow = new FindReplaceWindow(EditorTextBox);
        findWindow.Owner = this;
        findWindow.ShowDialog();
    }

    private void FindReplace_Click(object sender, RoutedEventArgs e)
    {
        var findReplaceWindow = new FindReplaceWindow(EditorTextBox);
        findReplaceWindow.Owner = this;
        findReplaceWindow.ShowDialog();
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        var settingsWindow = new SettingsWindow(
            (int)EditorTextBox.FontSize,
            ThemeManager.CurrentTheme);
        settingsWindow.Owner = this;

        if (settingsWindow.ShowDialog() == true)
        {
            EditorTextBox.FontSize = settingsWindow.SettingsFontSize;
            ThemeManager.SaveSettings(settingsWindow.Theme, settingsWindow.SettingsFontSize);
            ThemeManager.ApplyTheme(settingsWindow.Theme);
            UpdateThemeMenuCheckmark();
            ReapplySyntaxHighlighting();
        }
    }

    private void SetTheme_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem menuItem && menuItem.Tag is string theme)
        {
            ThemeManager.SaveSettings(theme, (int)EditorTextBox.FontSize);
            ThemeManager.ApplyTheme(theme);
            UpdateThemeMenuCheckmark();
            ReapplySyntaxHighlighting();
            StatusText.Text = $"Theme changed to {theme}";
        }
    }

    private void ReapplySyntaxHighlighting()
    {
        SyntaxHighlighter.ApplyHighlighting(EditorTextBox);
    }

    private void UpdateThemeMenuCheckmark()
    {
        if (ThemeMenu?.Items.Count > 0)
        {
            foreach (MenuItem item in ThemeMenu.Items)
            {
                if (item.Tag is string theme)
                {
                    item.IsChecked = theme == ThemeManager.CurrentTheme;
                }
            }
        }
    }
}

// Simple command implementation for keyboard shortcuts
public class RelayCommand : ICommand
{
    private readonly Action<object> _execute;
    private readonly Func<object, bool>? _canExecute;

    public RelayCommand(Action<object> execute, Func<object, bool>? canExecute = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged
    {
        add { CommandManager.RequerySuggested += value; }
        remove { CommandManager.RequerySuggested -= value; }
    }

    public bool CanExecute(object? parameter)
    {
        return _canExecute == null || _canExecute(parameter!);
    }

    public void Execute(object? parameter)
    {
        _execute(parameter!);
    }
}