using Microsoft.Win32;
using System.IO;
using System.Windows;

namespace dnet_cs_gh;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly SymbolicCalculator _calculator = new();
    private string? _currentFilePath;

    public MainWindow()
    {
        InitializeComponent();
    }

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        var openFileDialog = new OpenFileDialog
        {
            Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*",
            Title = "Open Sheet"
        };

        if (openFileDialog.ShowDialog() == true)
        {
            try
            {
                EditorTextBox.Text = File.ReadAllText(openFileDialog.FileName);
                _currentFilePath = openFileDialog.FileName;
                Title = $"Pocket Sheet Calculator - {Path.GetFileName(_currentFilePath)}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error opening file: {ex.Message}", "Error", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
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
            SaveAs();
        }
    }

    private void SaveAs()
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
            Title = $"Pocket Sheet Calculator - {Path.GetFileName(_currentFilePath)}";
        }
    }

    private void SaveToFile(string filePath)
    {
        try
        {
            File.WriteAllText(filePath, EditorTextBox.Text);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error saving file: {ex.Message}", "Error", 
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Quit_Click(object sender, RoutedEventArgs e)
    {
        Application.Current.Shutdown();
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        EditorTextBox.Text = _calculator.ClearResults(EditorTextBox.Text);
    }

    private void Evaluate_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var result = _calculator.EvaluateSheet(EditorTextBox.Text);
            EditorTextBox.Text = result;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error evaluating: {ex.Message}", "Evaluation Error", 
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}