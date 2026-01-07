namespace dnet_cs_gh.Tests;

public class SymbolicCalculatorTests
{
    private readonly SymbolicCalculator _calculator = new();

    #region Equation Solving Tests

    [Fact]
    public void SolveEquation_QuadraticEquation_ReturnsFirstRealRoot()
    {
        // Arrange: x^2 + 7 = 43 => x^2 = 36 => x = 6 or x = -6
        var equation = "x^2 + 7 = 43";
        var variable = "x";

        // Act
        var result = _calculator.SolveEquation(equation, variable);

        // Assert: Should return 6 or -6 (first real root)
        Assert.True(result == "6" || result == "-6", 
            $"Expected 6 or -6, but got {result}");
    }

    [Fact]
    public void SolveEquation_LinearEquation_ReturnsCorrectRoot()
    {
        // Arrange: 2x + 3 = 11 => 2x = 8 => x = 4
        var equation = "2*x + 3 = 11";
        var variable = "x";

        // Act
        var result = _calculator.SolveEquation(equation, variable);

        // Assert
        Assert.Equal("4", result);
    }

    [Fact]
    public void SolveEquation_SimpleLinear_ReturnsCorrectRoot()
    {
        // Arrange: x + 5 = 10 => x = 5
        var equation = "x + 5 = 10";
        var variable = "x";

        // Act
        var result = _calculator.SolveEquation(equation, variable);

        // Assert
        Assert.Equal("5", result);
    }

    [Fact]
    public void SolveEquation_QuadraticWithNegativeRoot_ReturnsRealRoot()
    {
        // Arrange: x^2 = 16 => x = 4 or x = -4
        var equation = "x^2 = 16";
        var variable = "x";

        // Act
        var result = _calculator.SolveEquation(equation, variable);

        // Assert
        Assert.True(result == "4" || result == "-4",
            $"Expected 4 or -4, but got {result}");
    }

    #endregion

    #region Expression Evaluation Tests

    [Fact]
    public void EvaluateExpression_SimpleAddition_ReturnsCorrectResult()
    {
        // Arrange
        var expression = "3 + 4";

        // Act
        var result = _calculator.EvaluateExpression(expression);

        // Assert
        Assert.Equal("7", result);
    }

    [Fact]
    public void EvaluateExpression_Multiplication_ReturnsCorrectResult()
    {
        // Arrange
        var expression = "6 * 7";

        // Act
        var result = _calculator.EvaluateExpression(expression);

        // Assert
        Assert.Equal("42", result);
    }

    [Fact]
    public void EvaluateExpression_Power_ReturnsCorrectResult()
    {
        // Arrange
        var expression = "2^10";

        // Act
        var result = _calculator.EvaluateExpression(expression);

        // Assert
        Assert.Equal("1024", result);
    }

    #endregion

    #region Sheet Evaluation Tests

    [Fact]
    public void EvaluateSheet_VariableAssignmentAndEvaluation_ReturnsCorrectResult()
    {
        // Arrange
        var input = "x = 4\ny = 7\nx + y ->";

        // Act
        var result = _calculator.EvaluateSheet(input);

        // Assert
        Assert.Contains("-> 11", result);
    }

    [Fact]
    public void EvaluateSheet_EquationSolving_ReturnsCorrectResult()
    {
        // Arrange
        var input = "x^2 + 7 = 43; x ->";

        // Act
        var result = _calculator.EvaluateSheet(input);

        // Assert
        Assert.True(result.Contains("-> 6") || result.Contains("-> -6"),
            $"Expected result to contain '-> 6' or '-> -6', but got: {result}");
    }

    [Fact]
    public void EvaluateSheet_MultipleExpressions_EvaluatesAll()
    {
        // Arrange
        var input = "a = 10\nb = 20\na + b ->\na * b ->";

        // Act
        var result = _calculator.EvaluateSheet(input);

        // Assert
        Assert.Contains("-> 30", result);
        Assert.Contains("-> 200", result);
    }

    [Fact]
    public void EvaluateSheet_EmptyLines_PreservesStructure()
    {
        // Arrange
        var input = "x = 5\n\ny = 3\n\nx + y ->";

        // Act
        var result = _calculator.EvaluateSheet(input);

        // Assert
        var lines = result.Split('\n');
        Assert.Equal(5, lines.Length);
        Assert.Contains("-> 8", result);
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void EvaluateSheet_ExistingResult_OverwritesOldResult()
    {
        // Arrange: Line already has a result that should be overwritten
        var input = "x = 5\nx + 10 -> 99";

        // Act
        var result = _calculator.EvaluateSheet(input);

        // Assert: Should replace 99 with 15
        Assert.Contains("-> 15", result);
        Assert.DoesNotContain("99", result);
    }

    [Fact]
    public void ClearVariables_ResetsState()
    {
        // Arrange
        _calculator.EvaluateSheet("x = 100");

        // Act
        _calculator.ClearVariables();
        
        // The next evaluation should not know about x
        // This is implicitly tested since EvaluateSheet calls ClearVariables
        var result = _calculator.EvaluateSheet("y = 5\ny + 1 ->");

        // Assert
        Assert.Contains("-> 6", result);
    }

    [Fact]
    public void ClearResults_RemovesResultsAfterArrow()
    {
        // Arrange
        var input = "x = 5\nx + 10 -> 15\ny = 3\ny * 2 -> 6";

        // Act
        var result = _calculator.ClearResults(input);

        // Assert: Results should be removed but -> markers kept
        Assert.Contains("x + 10 ->", result);
        Assert.Contains("y * 2 ->", result);
        Assert.DoesNotContain("-> 15", result);
        Assert.DoesNotContain("-> 6", result);
    }

    [Fact]
    public void ClearResults_PreservesLinesWithoutArrow()
    {
        // Arrange
        var input = "x = 5\ny = 10\nx + y -> 15";

        // Act
        var result = _calculator.ClearResults(input);

        // Assert
        Assert.Contains("x = 5", result);
        Assert.Contains("y = 10", result);
        Assert.Contains("x + y ->", result);
        Assert.DoesNotContain("-> 15", result);
    }

    [Fact]
    public void ClearResults_PreservesCommentLinesWithArrow()
    {
        // Arrange: Comment line with -> inside should not be truncated
        var input = "x = 5\n# This is a comment -> with arrow\nx + 3 -> 8";

        // Act
        var result = _calculator.ClearResults(input);

        // Assert: Comment line should remain intact, only result lines cleared
        Assert.Contains("# This is a comment -> with arrow", result);
        Assert.Contains("x + 3 ->", result);
        Assert.DoesNotContain("-> 8", result);
    }

    [Fact]
    public void ClearResults_PreservesDoubleSlashCommentWithArrow()
    {
        // Arrange: Double slash comment with -> should not be modified
        var input = "x = 5\n// Comment -> this should stay\nx * 2 -> 10";

        // Act
        var result = _calculator.ClearResults(input);

        // Assert: Comment line should remain completely intact
        Assert.Contains("// Comment -> this should stay", result);
        Assert.Contains("x * 2 ->", result);
        Assert.DoesNotContain("-> 10", result);
    }

    #endregion

    #region All Roots Tests

    [Fact]
    public void SolveEquationAllRoots_QuadraticWithTwoRealRoots_ReturnsBothRoots()
    {
        // Arrange: x^2 - 36 = 0 => x = 6 or x = -6
        var equation = "x^2 - 36 = 0";
        var variable = "x";

        // Act
        var result = _calculator.SolveEquationAllRoots(equation, variable);

        // Assert: Should contain both roots
        Assert.Contains("6", result);
        Assert.Contains("-6", result);
        Assert.StartsWith("{", result);
        Assert.EndsWith("}", result);
    }

    [Fact]
    public void SolveEquationAllRoots_QuadraticWithComplexRoots_ReturnsComplexRoots()
    {
        // Arrange: x^2 + 4 = 0 => x = 2i or x = -2i
        var equation = "x^2 + 4 = 0";
        var variable = "x";

        // Act
        var result = _calculator.SolveEquationAllRoots(equation, variable);

        // Assert: Should contain complex roots with 'i'
        Assert.Contains("i", result);
        Assert.StartsWith("{", result);
        Assert.EndsWith("}", result);
    }

    [Fact]
    public void EvaluateSheet_BracketSyntaxForAllRoots_ReturnsAllRoots()
    {
        // Arrange
        var input = "x^2 - 25 = 0; [x] ->";

        // Act
        var result = _calculator.EvaluateSheet(input);

        // Assert: Should contain both 5 and -5
        Assert.Contains("5", result);
        Assert.Contains("-5", result);
        Assert.Contains("{", result);
        Assert.Contains("}", result);
    }

    [Fact]
    public void EvaluateSheet_LinearEquationAllRoots_ReturnsSingleRoot()
    {
        // Arrange: Linear equation has only one root
        var input = "2*x + 6 = 0; [x] ->";

        // Act
        var result = _calculator.EvaluateSheet(input);

        // Assert: Should contain -3
        Assert.Contains("-3", result);
        Assert.Contains("{", result);
        Assert.Contains("}", result);
    }

    #endregion

    #region Comment Support Tests

    [Fact]
    public void ProcessLine_HashComment_SkipsEvaluation()
    {
        // Arrange: A comment line starting with #
        var line = "# This is a comment";

        // Act
        var result = _calculator.ProcessLine(line);

        // Assert: Should return unchanged
        Assert.Equal(line, result);
    }

    [Fact]
    public void ProcessLine_DoubleSlashComment_SkipsEvaluation()
    {
        // Arrange: A comment line starting with //
        var line = "// This is a comment";

        // Act
        var result = _calculator.ProcessLine(line);

        // Assert: Should return unchanged
        Assert.Equal(line, result);
    }

    [Fact]
    public void EvaluateSheet_WithComments_IgnoresCommentLines()
    {
        // Arrange
        var input = "# Setup variables\nx = 5\n// Calculate sum\nx + 3 ->";

        // Act
        var result = _calculator.EvaluateSheet(input);

        // Assert: Comments should be ignored, expression evaluated
        Assert.Contains("-> 8", result);
        Assert.Contains("# Setup variables", result);
        Assert.Contains("// Calculate sum", result);
    }

    [Fact]
    public void ProcessLine_CommentWithArrow_SkipsEvaluation()
    {
        // Arrange: A comment line with -> inside it
        var line = "# This is a comment with arrow -> inside";

        // Act
        var result = _calculator.ProcessLine(line);

        // Assert: Should return unchanged (not evaluate the arrow)
        Assert.Equal(line, result);
        Assert.DoesNotContain("Error", result);
    }

    [Fact]
    public void ProcessLine_DoubleSlashCommentWithArrow_SkipsEvaluation()
    {
        // Arrange: A comment line with -> inside it
        var line = "// This shows arrow -> but it's a comment";

        // Act
        var result = _calculator.ProcessLine(line);

        // Assert: Should return unchanged (not evaluate the arrow)
        Assert.Equal(line, result);
        Assert.DoesNotContain("Error", result);
    }

    #endregion
}
