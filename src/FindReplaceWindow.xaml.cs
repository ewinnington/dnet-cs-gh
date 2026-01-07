using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace dnet_cs_gh;

public partial class FindReplaceWindow : Window
{
    private RichTextBox? _targetRichTextBox;
    private int _currentSearchIndex = 0;

    public FindReplaceWindow(RichTextBox targetRichTextBox)
    {
        InitializeComponent();
        _targetRichTextBox = targetRichTextBox;
        FindTextBox.Focus();
        Loaded += (s, e) => ThemeManager.ApplyTitleBarTheme(this, ThemeManager.CurrentTheme == "Dark");
    }

    private string GetTargetText()
    {
        if (_targetRichTextBox == null) return string.Empty;
        return SyntaxHighlighter.GetText(_targetRichTextBox);
    }

    private void SetTargetText(string text)
    {
        if (_targetRichTextBox == null) return;
        SyntaxHighlighter.SetText(_targetRichTextBox, text);
    }

    private void FindNext_Click(object sender, RoutedEventArgs e)
    {
        if (_targetRichTextBox == null || string.IsNullOrEmpty(FindTextBox.Text))
            return;

        var text = GetTargetText();
        var searchText = FindTextBox.Text;
        var index = text.IndexOf(searchText, _currentSearchIndex, StringComparison.CurrentCultureIgnoreCase);

        if (index >= 0)
        {
            _targetRichTextBox.Focus();
            SelectTextInRichTextBox(index, searchText.Length);
            _currentSearchIndex = index + searchText.Length;
        }
        else if (_currentSearchIndex > 0)
        {
            _currentSearchIndex = 0;
            MessageBox.Show("Search reached the end. Starting from the beginning.", "Find", 
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        else
        {
            MessageBox.Show($"'{searchText}' not found.", "Find", 
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void SelectTextInRichTextBox(int startIndex, int length)
    {
        if (_targetRichTextBox == null) return;

        var start = _targetRichTextBox.Document.ContentStart;
        var startPointer = GetTextPositionAtOffset(start, startIndex);
        var endPointer = GetTextPositionAtOffset(start, startIndex + length);

        if (startPointer != null && endPointer != null)
        {
            _targetRichTextBox.Selection.Select(startPointer, endPointer);
        }
    }

    private static TextPointer? GetTextPositionAtOffset(TextPointer start, int offset)
    {
        var current = start;
        var count = 0;

        while (current != null && count < offset)
        {
            if (current.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.Text)
            {
                var runLength = current.GetTextRunLength(LogicalDirection.Forward);
                var remaining = offset - count;

                if (remaining <= runLength)
                {
                    return current.GetPositionAtOffset(remaining);
                }

                count += runLength;
            }
            current = current.GetNextContextPosition(LogicalDirection.Forward);
        }

        return current;
    }

    private void FindAll_Click(object sender, RoutedEventArgs e)
    {
        if (_targetRichTextBox == null || string.IsNullOrEmpty(FindTextBox.Text))
            return;

        var text = GetTargetText();
        var searchText = FindTextBox.Text;
        var count = 0;
        var index = 0;

        while ((index = text.IndexOf(searchText, index, StringComparison.CurrentCultureIgnoreCase)) >= 0)
        {
            count++;
            index += searchText.Length;
        }

        MessageBox.Show($"Found {count} occurrence(s).", "Find All",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void Replace_Click(object sender, RoutedEventArgs e)
    {
        if (_targetRichTextBox == null || string.IsNullOrEmpty(FindTextBox.Text))
            return;

        if (!_targetRichTextBox.Selection.IsEmpty)
        {
            _targetRichTextBox.Selection.Text = ReplaceTextBox.Text;
            FindNext_Click(sender, e);
        }
        else
        {
            FindNext_Click(sender, e);
        }
    }

    private void ReplaceAll_Click(object sender, RoutedEventArgs e)
    {
        if (_targetRichTextBox == null || string.IsNullOrEmpty(FindTextBox.Text))
            return;

        var text = GetTargetText();
        var searchText = FindTextBox.Text;
        var replaceText = ReplaceTextBox.Text;
        
        // Count occurrences first
        var count = 0;
        var tempIndex = 0;
        while ((tempIndex = text.IndexOf(searchText, tempIndex, StringComparison.CurrentCultureIgnoreCase)) >= 0)
        {
            count++;
            tempIndex += searchText.Length;
        }
        
        var newText = text.Replace(searchText, replaceText, StringComparison.CurrentCultureIgnoreCase);
        SetTargetText(newText);
        _currentSearchIndex = 0;

        MessageBox.Show($"Replaced {count} occurrence(s).", "Replace All",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Escape)
        {
            Close();
            e.Handled = true;
        }
    }
}
