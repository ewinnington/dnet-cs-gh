using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace dnet_cs_gh;

/// <summary>
/// Provides syntax highlighting for the calculator editor.
/// </summary>
public static class SyntaxHighlighter
{
    // Get brushes from current theme resources
    private static SolidColorBrush GetCommentBrush() => 
        Application.Current.TryFindResource("CommentBrush") as SolidColorBrush 
        ?? new SolidColorBrush(Color.FromRgb(0, 128, 0));
    
    private static SolidColorBrush GetResultBrush() => 
        Application.Current.TryFindResource("ResultBrush") as SolidColorBrush 
        ?? new SolidColorBrush(Color.FromRgb(0, 0, 200));
    
    private static SolidColorBrush GetVariableBrush() => 
        Application.Current.TryFindResource("VariableBrush") as SolidColorBrush 
        ?? new SolidColorBrush(Color.FromRgb(128, 0, 128));
    
    private static SolidColorBrush GetErrorBrush() => 
        Application.Current.TryFindResource("ErrorBrush") as SolidColorBrush 
        ?? new SolidColorBrush(Color.FromRgb(200, 0, 0));

    /// <summary>
    /// Gets the plain text content from a RichTextBox.
    /// </summary>
    public static string GetText(RichTextBox richTextBox)
    {
        var textRange = new TextRange(
            richTextBox.Document.ContentStart,
            richTextBox.Document.ContentEnd);
        return textRange.Text.TrimEnd();
    }

    /// <summary>
    /// Sets the text content of a RichTextBox with syntax highlighting.
    /// </summary>
    public static void SetText(RichTextBox richTextBox, string text)
    {
        richTextBox.Document.Blocks.Clear();
        
        if (string.IsNullOrEmpty(text))
        {
            richTextBox.Document.Blocks.Add(new Paragraph());
            return;
        }

        var lines = text.Split('\n');
        
        foreach (var line in lines)
        {
            var paragraph = CreateHighlightedParagraph(line.TrimEnd('\r'));
            richTextBox.Document.Blocks.Add(paragraph);
        }
    }

    /// <summary>
    /// Applies syntax highlighting to the current content of a RichTextBox.
    /// </summary>
    public static void ApplyHighlighting(RichTextBox richTextBox)
    {
        var text = GetText(richTextBox);
        
        // Save caret position
        var caretOffset = GetCaretOffset(richTextBox);
        
        SetText(richTextBox, text);
        
        // Restore caret position
        SetCaretOffset(richTextBox, caretOffset);
    }

    /// <summary>
    /// Creates a highlighted paragraph for a single line of text.
    /// </summary>
    private static Paragraph CreateHighlightedParagraph(string line)
    {
        var paragraph = new Paragraph { Margin = new Thickness(0) };
        var trimmed = line.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            paragraph.Inlines.Add(new Run(line));
            return paragraph;
        }

        // Comment lines: green italic
        if (trimmed.StartsWith("#") || trimmed.StartsWith("//"))
        {
            paragraph.Inlines.Add(new Run(line)
            {
                Foreground = GetCommentBrush(),
                FontStyle = FontStyles.Italic
            });
            return paragraph;
        }

        // Check for evaluation lines with results (contains "->")
        var arrowIndex = line.IndexOf("->");
        if (arrowIndex >= 0)
        {
            var beforeArrow = line.Substring(0, arrowIndex);
            var arrowAndAfter = line.Substring(arrowIndex);

            // Add expression part (before arrow)
            AddExpressionPart(paragraph, beforeArrow);

            // Add arrow
            paragraph.Inlines.Add(new Run("->"));

            // Add result part (after arrow) - italic and themed color
            if (arrowAndAfter.Length > 2)
            {
                var resultPart = arrowAndAfter.Substring(2);
                var isError = resultPart.TrimStart().StartsWith("Error");
                paragraph.Inlines.Add(new Run(resultPart)
                {
                    FontStyle = FontStyles.Italic,
                    Foreground = isError ? GetErrorBrush() : GetResultBrush()
                });
            }

            return paragraph;
        }

        // Check for variable assignment (var = value)
        var assignmentMatch = Regex.Match(line, @"^(\s*)([a-zA-Z_][a-zA-Z0-9_]*)(\s*=\s*)(.*)$");
        if (assignmentMatch.Success)
        {
            var leadingSpace = assignmentMatch.Groups[1].Value;
            var variableName = assignmentMatch.Groups[2].Value;
            var equalsSign = assignmentMatch.Groups[3].Value;
            var value = assignmentMatch.Groups[4].Value;

            if (!string.IsNullOrEmpty(leadingSpace))
                paragraph.Inlines.Add(new Run(leadingSpace));

            // Variable name in bold with theme color
            paragraph.Inlines.Add(new Run(variableName)
            {
                FontWeight = FontWeights.Bold,
                Foreground = GetVariableBrush()
            });

            paragraph.Inlines.Add(new Run(equalsSign));
            paragraph.Inlines.Add(new Run(value));

            return paragraph;
        }

        // Default: plain text
        paragraph.Inlines.Add(new Run(line));
        return paragraph;
    }

    /// <summary>
    /// Adds an expression part with variable highlighting.
    /// </summary>
    private static void AddExpressionPart(Paragraph paragraph, string expression)
    {
        // Find variable names in the expression and highlight them
        var variablePattern = @"([a-zA-Z_][a-zA-Z0-9_]*)";
        var lastIndex = 0;
        
        foreach (Match match in Regex.Matches(expression, variablePattern))
        {
            // Add text before the variable
            if (match.Index > lastIndex)
            {
                paragraph.Inlines.Add(new Run(expression.Substring(lastIndex, match.Index - lastIndex)));
            }

            // Check if this is a function name (followed by parenthesis) or a keyword
            var afterMatch = match.Index + match.Length;
            var isFunction = afterMatch < expression.Length && expression[afterMatch] == '(';
            var word = match.Value.ToLower();
            var isKeyword = word == "sqrt" || word == "sin" || word == "cos" || word == "tan" || 
                           word == "log" || word == "ln" || word == "abs" || word == "exp";

            if (!isFunction && !isKeyword && !double.TryParse(match.Value, out _))
            {
                // Variable name - bold with theme color
                paragraph.Inlines.Add(new Run(match.Value)
                {
                    FontWeight = FontWeights.Bold,
                    Foreground = GetVariableBrush()
                });
            }
            else
            {
                paragraph.Inlines.Add(new Run(match.Value));
            }

            lastIndex = match.Index + match.Length;
        }

        // Add remaining text
        if (lastIndex < expression.Length)
        {
            paragraph.Inlines.Add(new Run(expression.Substring(lastIndex)));
        }
    }

    /// <summary>
    /// Gets the caret offset from the start of the document.
    /// </summary>
    private static int GetCaretOffset(RichTextBox richTextBox)
    {
        var caretPosition = richTextBox.CaretPosition;
        var start = richTextBox.Document.ContentStart;
        return start.GetOffsetToPosition(caretPosition);
    }

    /// <summary>
    /// Sets the caret offset from the start of the document.
    /// </summary>
    private static void SetCaretOffset(RichTextBox richTextBox, int offset)
    {
        try
        {
            var start = richTextBox.Document.ContentStart;
            var newPosition = start.GetPositionAtOffset(offset);
            if (newPosition != null)
            {
                richTextBox.CaretPosition = newPosition;
            }
        }
        catch
        {
            // If offset is invalid, move to end
            richTextBox.CaretPosition = richTextBox.Document.ContentEnd;
        }
    }
}
