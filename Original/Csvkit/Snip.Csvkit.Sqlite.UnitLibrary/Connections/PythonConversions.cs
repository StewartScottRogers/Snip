using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Sqlite.Connections;

/// <summary>What SQLAlchemy makes of the text in a URL with <c>int</c>, <c>float</c> and its own <c>asbool</c>.</summary>
internal static class PythonConversions
{
    private const string Digits = "[0-9]+(?:_[0-9]+)*";

    private static readonly Regex Integer = new($@"\A\s*[+-]?{Digits}\s*\z");

    private static readonly Regex Float = new(
        $@"\A\s*[+-]?(?:(?:{Digits}\.?(?:{Digits})?|\.{Digits})(?:e[+-]?{Digits})?|inf(?:inity)?|nan)\s*\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly string[] TrueWords = ["true", "yes", "on", "y", "t", "1"];

    private static readonly string[] FalseWords = ["false", "no", "off", "n", "f", "0"];

    /// <summary><c>int(text)</c>, for ASCII digits.</summary>
    /// <exception cref="PythonException">CPython's <c>ValueError</c>.</exception>
    internal static BigInteger ToInteger(string text) =>
        Integer.IsMatch(text)
            ? BigInteger.Parse(text.Replace("_", string.Empty, StringComparison.Ordinal), NumberStyles.Integer, CultureInfo.InvariantCulture)
            : throw new PythonException("ValueError", $"invalid literal for int() with base 10: {PythonStrings.Repr(text)}");

    /// <summary>Fails when <c>float(text)</c> would.</summary>
    /// <exception cref="PythonException">CPython's <c>ValueError</c>.</exception>
    internal static void RequireFloat(string text)
    {
        if (!Float.IsMatch(text))
        {
            throw new PythonException("ValueError", $"could not convert string to float: {PythonStrings.Repr(text)}");
        }
    }

    /// <summary><c>asbool(text)</c> (<c>util/langhelpers.py</c>).</summary>
    /// <exception cref="PythonException">SQLAlchemy's <c>ValueError</c>.</exception>
    internal static bool ToBoolean(string text)
    {
        string word = text.Trim().ToLowerInvariant();
        bool isTrue = TrueWords.Contains(word);
        return isTrue || FalseWords.Contains(word)
            ? isTrue
            : throw new PythonException("ValueError", $"String is not true/false: {PythonStrings.Repr(word)}");
    }
}
