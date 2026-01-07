using AngouriMath;
using AngouriMath.Extensions;
using System.Text.RegularExpressions;

namespace dnet_cs_gh;

/// <summary>
/// A symbolic calculator that evaluates expressions, handles variable assignments,
/// and solves equations.
/// </summary>
public class SymbolicCalculator
{
    private readonly Dictionary<string, Entity> _variables = new();

    /// <summary>
    /// Gets the count of stored variables.
    /// </summary>
    public int GetVariableCount()
    {
        return _variables.Count;
    }

    /// <summary>
    /// Clears all stored variables.
    /// </summary>
    public void ClearVariables()
    {
        _variables.Clear();
    }

    /// <summary>
    /// Clears all results after -> markers in the input text.
    /// </summary>
    /// <param name="input">The multiline input text.</param>
    /// <returns>The text with results removed (keeping the -> markers).</returns>
    public string ClearResults(string input)
    {
        var lines = input.Split('\n');
        var results = new List<string>();

        foreach (var line in lines)
        {
            var trimmedLine = line.TrimEnd('\r');
            var trimmed = trimmedLine.Trim();
            
            // Skip comments - don't process them at all
            if (trimmed.StartsWith("#") || trimmed.StartsWith("//"))
            {
                results.Add(trimmedLine);
                continue;
            }
            
            var arrowIndex = trimmedLine.IndexOf("->");
            if (arrowIndex >= 0)
            {
                // Keep everything up to and including ->
                results.Add(trimmedLine.Substring(0, arrowIndex + 2));
            }
            else
            {
                results.Add(trimmedLine);
            }
        }

        return string.Join('\n', results);
    }

    /// <summary>
    /// Evaluates multiple lines of input, processing variable assignments,
    /// expression evaluations, and equation solving.
    /// </summary>
    /// <param name="input">The multiline input text.</param>
    /// <returns>The processed text with results appended to evaluation lines.</returns>
    public string EvaluateSheet(string input)
    {
        ClearVariables();
        var lines = input.Split('\n');
        var results = new List<string>();

        foreach (var line in lines)
        {
            var trimmedLine = line.TrimEnd('\r');
            var processedLine = ProcessLine(trimmedLine);
            results.Add(processedLine);
        }

        return string.Join('\n', results);
    }

    /// <summary>
    /// Processes a single line of input.
    /// </summary>
    /// <param name="line">The line to process.</param>
    /// <returns>The processed line, possibly with a result appended.</returns>
    public string ProcessLine(string line)
    {
        var trimmed = line.Trim();

        if (string.IsNullOrWhiteSpace(trimmed))
            return line;

        // Check if it's a comment (starts with # or //)
        if (trimmed.StartsWith("#") || trimmed.StartsWith("//"))
            return line;

        // Check if it's an evaluation request (ends with ->)
        if (trimmed.Contains("->"))
        {
            return ProcessEvaluation(line, trimmed);
        }

        // Check if it's a variable assignment (contains = but not ==)
        if (IsVariableAssignment(trimmed))
        {
            ProcessAssignment(trimmed);
            return line;
        }

        return line;
    }

    /// <summary>
    /// Checks if a line is a variable assignment.
    /// </summary>
    private static bool IsVariableAssignment(string line)
    {
        // Match pattern: variable = expression (but not == for equality)
        var match = Regex.Match(line, @"^\s*([a-zA-Z_][a-zA-Z0-9_]*)\s*=\s*(.+)$");
        if (!match.Success) return false;

        // Make sure it's not an equation (contains ; or another =)
        var rightSide = match.Groups[2].Value;
        return !rightSide.Contains(';') && !rightSide.Contains('=');
    }

    /// <summary>
    /// Processes a variable assignment line.
    /// </summary>
    private void ProcessAssignment(string line)
    {
        var match = Regex.Match(line, @"^\s*([a-zA-Z_][a-zA-Z0-9_]*)\s*=\s*(.+)$");
        if (!match.Success) return;

        var variableName = match.Groups[1].Value;
        var expression = match.Groups[2].Value.Trim();

        try
        {
            var entity = MathS.FromString(expression);
            var substituted = SubstituteVariables(entity);
            var result = substituted.EvalNumerical();
            _variables[variableName] = result;
        }
        catch
        {
            // If evaluation fails, try to store the expression as-is
            try
            {
                var entity = MathS.FromString(expression);
                _variables[variableName] = SubstituteVariables(entity);
            }
            catch
            {
                // Ignore invalid expressions
            }
        }
    }

    /// <summary>
    /// Processes an evaluation line (containing ->).
    /// </summary>
    private string ProcessEvaluation(string originalLine, string trimmedLine)
    {
        // Split by -> to get the expression/equation part
        var arrowIndex = trimmedLine.IndexOf("->");
        var beforeArrow = trimmedLine.Substring(0, arrowIndex).Trim();

        // Check if it's an equation to solve (contains ; for "solve for variable")
        if (beforeArrow.Contains(';'))
        {
            return ProcessEquationSolving(originalLine, beforeArrow);
        }

        // Otherwise, it's a simple expression evaluation
        return ProcessExpressionEvaluation(originalLine, beforeArrow);
    }

    /// <summary>
    /// Processes equation solving (e.g., "x^2 + 7 = 43; x -> 6" or "x^2 - 36 = 0; [x] -> {6, -6}").
    /// </summary>
    private string ProcessEquationSolving(string originalLine, string input)
    {
        try
        {
            var parts = input.Split(';');
            if (parts.Length < 2) return AppendResult(originalLine, "Error: Invalid equation format");

            var equation = parts[0].Trim();
            var variablePart = parts[1].Trim();

            // Check if it's a request for all roots using [variable] syntax
            var allRootsMatch = Regex.Match(variablePart, @"^\[([a-zA-Z_][a-zA-Z0-9_]*)\]$");
            if (allRootsMatch.Success)
            {
                var variable = allRootsMatch.Groups[1].Value;
                var result = SolveEquationAllRoots(equation, variable);
                return AppendResult(originalLine, result);
            }

            // Otherwise, return first real root
            var result2 = SolveEquation(equation, variablePart);
            return AppendResult(originalLine, result2);
        }
        catch (Exception ex)
        {
            return AppendResult(originalLine, $"Error: {ex.Message}");
        }
    }

    /// <summary>
    /// Solves an equation for a given variable, returning the first real root.
    /// </summary>
    /// <param name="equation">The equation string (e.g., "x^2 + 7 = 43").</param>
    /// <param name="variable">The variable to solve for (e.g., "x").</param>
    /// <returns>The first real solution as a string.</returns>
    public string SolveEquation(string equation, string variable)
    {
        // Parse the equation
        Entity equationEntity;

        // Check if equation contains = sign
        if (equation.Contains('='))
        {
            var sides = equation.Split('=');
            if (sides.Length != 2)
                return "Error: Invalid equation format";

            var leftSide = MathS.FromString(sides[0].Trim());
            var rightSide = MathS.FromString(sides[1].Trim());

            // Substitute known variables
            leftSide = SubstituteVariables(leftSide);
            rightSide = SubstituteVariables(rightSide);

            // Create equation: left - right = 0
            equationEntity = (leftSide - rightSide);
        }
        else
        {
            equationEntity = MathS.FromString(equation);
            equationEntity = SubstituteVariables(equationEntity);
        }

        // Solve for the variable
        var varEntity = MathS.Var(variable);
        var solutions = equationEntity.SolveEquation(varEntity);

        // Find the first real solution
        if (solutions is Entity.Set.FiniteSet finiteSet)
        {
            foreach (var solution in finiteSet)
            {
                try
                {
                    var evaluated = solution.EvalNumerical();
                    // Check if imaginary part is zero (real number)
                    if (IsRealNumber(evaluated))
                    {
                        return FormatRealNumber(evaluated);
                    }
                }
                catch
                {
                    // Try next solution
                }
            }
        }

        return "No real solution found";
    }

    /// <summary>
    /// Solves an equation for a given variable, returning all roots.
    /// </summary>
    /// <param name="equation">The equation string (e.g., "x^2 - 36 = 0").</param>
    /// <param name="variable">The variable to solve for (e.g., "x").</param>
    /// <returns>All solutions formatted as "{root1, root2, ...}".</returns>
    public string SolveEquationAllRoots(string equation, string variable)
    {
        // Parse the equation
        Entity equationEntity;

        // Check if equation contains = sign
        if (equation.Contains('='))
        {
            var sides = equation.Split('=');
            if (sides.Length != 2)
                return "Error: Invalid equation format";

            var leftSide = MathS.FromString(sides[0].Trim());
            var rightSide = MathS.FromString(sides[1].Trim());

            // Substitute known variables
            leftSide = SubstituteVariables(leftSide);
            rightSide = SubstituteVariables(rightSide);

            // Create equation: left - right = 0
            equationEntity = (leftSide - rightSide);
        }
        else
        {
            equationEntity = MathS.FromString(equation);
            equationEntity = SubstituteVariables(equationEntity);
        }

        // Solve for the variable
        var varEntity = MathS.Var(variable);
        var solutions = equationEntity.SolveEquation(varEntity);

        // Collect all solutions
        var allRoots = new List<string>();

        if (solutions is Entity.Set.FiniteSet finiteSet)
        {
            foreach (var solution in finiteSet)
            {
                try
                {
                    var evaluated = solution.EvalNumerical();
                    if (IsRealNumber(evaluated))
                    {
                        allRoots.Add(FormatRealNumber(evaluated));
                    }
                    else
                    {
                        // Format complex number
                        allRoots.Add(FormatComplexNumber(evaluated));
                    }
                }
                catch
                {
                    // Try to add symbolic representation
                    allRoots.Add(solution.ToString());
                }
            }
        }

        if (allRoots.Count == 0)
            return "No solutions found";

        return "{" + string.Join(", ", allRoots) + "}";
    }

    /// <summary>
    /// Checks if a complex number is actually a real number (imaginary part is zero).
    /// </summary>
    private static bool IsRealNumber(Entity.Number.Complex complex)
    {
        try
        {
            var imaginary = (double)complex.ImaginaryPart.EvalNumerical().RealPart;
            return Math.Abs(imaginary) < 1e-10;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Formats a complex number as a real number string.
    /// </summary>
    private static string FormatRealNumber(Entity.Number.Complex complex)
    {
        var realValue = (double)complex.RealPart.EvalNumerical().RealPart;
        
        // Check if it's close to an integer
        var rounded = Math.Round(realValue);
        if (Math.Abs(realValue - rounded) < 1e-10)
        {
            return ((long)rounded).ToString();
        }
        
        return realValue.ToString("G10");
    }

    /// <summary>
    /// Formats a complex number as a string (e.g., "3 + 2i" or "3 - 2i").
    /// </summary>
    private static string FormatComplexNumber(Entity.Number.Complex complex)
    {
        var realValue = (double)complex.RealPart.EvalNumerical().RealPart;
        var imagValue = (double)complex.ImaginaryPart.EvalNumerical().RealPart;

        // Format real part
        string realStr;
        var realRounded = Math.Round(realValue);
        if (Math.Abs(realValue - realRounded) < 1e-10)
            realStr = ((long)realRounded).ToString();
        else
            realStr = realValue.ToString("G10");

        // Format imaginary part
        var imagRounded = Math.Round(imagValue);
        double imagAbs = Math.Abs(imagValue);
        string imagStr;
        if (Math.Abs(imagAbs - Math.Round(imagAbs)) < 1e-10)
            imagStr = ((long)Math.Round(imagAbs)).ToString();
        else
            imagStr = imagAbs.ToString("G10");

        // Combine
        if (imagValue >= 0)
            return $"{realStr} + {imagStr}i";
        else
            return $"{realStr} - {imagStr}i";
    }

    /// <summary>
    /// Processes a simple expression evaluation.
    /// </summary>
    private string ProcessExpressionEvaluation(string originalLine, string expression)
    {
        try
        {
            var result = EvaluateExpression(expression);
            return AppendResult(originalLine, result);
        }
        catch (Exception ex)
        {
            return AppendResult(originalLine, $"Error: {ex.Message}");
        }
    }

    /// <summary>
    /// Evaluates a mathematical expression.
    /// </summary>
    /// <param name="expression">The expression to evaluate.</param>
    /// <returns>The result as a string.</returns>
    public string EvaluateExpression(string expression)
    {
        var entity = MathS.FromString(expression);
        var substituted = SubstituteVariables(entity);
        var result = substituted.EvalNumerical();

        // Format the result
        if (IsRealNumber(result))
        {
            return FormatRealNumber(result);
        }

        return result.ToString();
    }

    /// <summary>
    /// Substitutes stored variables into an expression.
    /// </summary>
    private Entity SubstituteVariables(Entity entity)
    {
        var result = entity;
        foreach (var kvp in _variables)
        {
            result = result.Substitute(MathS.Var(kvp.Key), kvp.Value);
        }
        return result;
    }

    /// <summary>
    /// Appends a result to a line, handling existing -> markers.
    /// </summary>
    private static string AppendResult(string originalLine, string result)
    {
        var arrowIndex = originalLine.IndexOf("->");
        if (arrowIndex >= 0)
        {
            // Truncate everything after -> and append new result
            var beforeArrow = originalLine.Substring(0, arrowIndex + 2);
            return $"{beforeArrow} {result}";
        }
        return $"{originalLine} -> {result}";
    }
}
