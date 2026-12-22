using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Sqlite.Connections;

/// <summary>
/// The value csvkit 2.2.0's <c>parse_list</c> (<c>cli.py</c> lines 582-590) gives an option: <c>ast.literal_eval</c> of its
/// text, or the text itself where that raises <c>ValueError</c>, as it does for a bare word.
/// </summary>
internal static class PythonLiteral
{
    // The keywords that may stand between, before or after the names of an expression.
    private static readonly string[] ExpressionKeywords =
        ["and", "await", "else", "False", "for", "if", "in", "is", "lambda", "None", "not", "or", "True", "yield"];

    private static readonly Dictionary<string, object?> Constants = new() { ["None"] = null, ["True"] = true, ["False"] = false };

    private static readonly Regex Names = new(@"\A(?<name>[^\W\d]\w*)(?:[ \t]+(?<name>[^\W\d]\w*))+\z");

    private static readonly Regex Integer = new(@"\A[+-]?(?:0|[1-9][0-9]*)\z");

    private static readonly Regex Fraction = new(@"\A[+-]?(?:0|[1-9][0-9]*)\.[0-9]*\z");

    private static readonly Regex QuotedText = new("""\A(?:'[^'\\\n]*'|"[^"\\\n]*")\z""");

    /// <summary>
    /// Evaluates <c>None</c>, <c>True</c>, <c>False</c>, a decimal number, or a quoted string with no backslash. Every other
    /// literal, such as a list, stays the text: no option that Snip supports takes one.
    /// </summary>
    /// <returns>null, a <see cref="bool"/>, a <see cref="BigInteger"/>, a <see cref="double"/> or a <see cref="string"/>.</returns>
    /// <exception cref="PythonException">CPython's <c>SyntaxError</c>, for names side by side.</exception>
    internal static object? Evaluate(string text)
    {
        string literal = text.Trim();
        RequireExpression(literal);
        if (Constants.TryGetValue(literal, out object? constant))
        {
            return constant;
        }

        if (Integer.IsMatch(literal))
        {
            return BigInteger.Parse(literal, CultureInfo.InvariantCulture);
        }

        if (Fraction.IsMatch(literal))
        {
            return double.Parse(literal, CultureInfo.InvariantCulture);
        }

        return QuotedText.IsMatch(literal) ? literal[1..^1] : text;
    }

    /// <summary>Whether Python counts a value that <see cref="Evaluate"/> gave as true.</summary>
    internal static bool IsTrue(object? value) => value switch
    {
        null => false,
        bool truth => truth,
        BigInteger integer => !integer.IsZero,
        double number => number != 0,
        _ => (string)value != string.Empty,
    };

    private static void RequireExpression(string literal)
    {
        Match names = Names.Match(literal);
        if (names.Success && !names.Groups["name"].Captures.Any(name => ExpressionKeywords.Contains(name.Value)))
        {
            throw new PythonException("SyntaxError", "invalid syntax (<unknown>, line 1)");
        }
    }
}
