using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Csv;
using Snip.DotNetRegex;

namespace Snip.Csvkit.Csvgrep;

/// <summary>
/// CPython 3.14's <c>re.compile</c> for csvgrep's <c>-r</c>/<c>--regex</c>: checks the pattern as
/// <c>re._parser</c> does, raising <c>re.PatternError</c> with CPython's message and position, and translates
/// it to a .NET <see cref="Regex"/> that searches the same text (ADR-0120).
/// </summary>
public static class PythonRegex
{
    /// <summary>The qualified name of the exception CPython raises for a bad pattern.</summary>
    public const string PatternErrorTypeName = "re.PatternError";

    /// <summary>Compiles a Python pattern on <c>str</c>.</summary>
    /// <param name="pattern">The Python pattern.</param>
    /// <returns>The .NET regular expression; <c>pattern.search(text)</c> is <see cref="Regex.IsMatch(string)"/>. It is the translation
    /// with lazy repetitions of what can match no text written so that .NET does not lose count in them (ADR-0483).</returns>
    /// <exception cref="PythonException"><c>re.PatternError</c>: the pattern is not valid.</exception>
    public static Regex Compile(string pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        string translated = ToDotNet(pattern);
        try
        {
            // Compiled first: the rewriter reads only what .NET takes.
            Regex regex = new(translated, RegexOptions.CultureInvariant);
            string rewritten = LazyRepetitionRewriter.Rewrite(translated, RegexOptions.CultureInvariant);
            return rewritten == translated ? regex : new Regex(rewritten, RegexOptions.CultureInvariant);
        }
        catch (ArgumentException error)
        {
            throw new PythonException(PatternErrorTypeName, error.Message);
        }
    }

    /// <summary>Translates a Python pattern on <c>str</c> to a .NET pattern that matches the same text.</summary>
    /// <param name="pattern">The Python pattern.</param>
    /// <returns>The .NET pattern.</returns>
    /// <exception cref="PythonException"><c>re.PatternError</c>: the pattern is not valid.</exception>
    public static string ToDotNet(string pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        return new PythonRegexTranslation(pattern).Run();
    }
}
