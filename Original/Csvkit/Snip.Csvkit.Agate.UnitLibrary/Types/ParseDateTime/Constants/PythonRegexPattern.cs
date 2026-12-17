using System.Text;

namespace Snip.Csvkit.Agate.Types.ParseDateTime.Constants;

/// <summary>
/// Translates a CPython 3.14 <c>re</c> pattern on <c>str</c>, as parsedatetime writes them, to a .NET
/// pattern that matches the same text, and ports <c>re.escape</c>.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><c>(?P&lt;name&gt;</c> becomes <c>(?&lt;name&gt;</c> and <c>(?P=name)</c> becomes <c>\k&lt;name&gt;</c>.</item>
/// <item>Every unnamed capturing group is named <c>g</c> and its Python number, so that .NET, which
/// numbers named groups left to right after the unnamed ones, numbers every group as Python does.</item>
/// <item>Python's Unicode <c>\s</c> is <c>str.isspace()</c>, which adds U+001C to U+001F to .NET's
/// <c>\s</c>; Python's <c>\w</c> is <c>str.isalnum()</c> or <c>_</c> (letters, decimal digits, letter
/// and other numbers, no marks); <c>\b</c> and <c>\B</c> follow that <c>\w</c>. <c>\d</c> is
/// <c>\p{Nd}</c> in both, so it is kept.</item>
/// </list>
/// </remarks>
public static class PythonRegexPattern
{
    /// <summary>Python's <c>\w</c> for <c>str</c>, as the members of a character class.</summary>
    private const string WordClass = @"\p{L}\p{Nd}\p{Nl}\p{No}_";

    /// <summary>Python's <c>\s</c> for <c>str</c>, as the members of a character class.</summary>
    private const string SpaceClass = @"\s\x1c-\x1f";

    /// <summary>CPython 3.14 <c>re._special_chars_map</c>'s characters, which <c>re.escape</c> backslashes.</summary>
    private const string SpecialCharacters = "()[]{}?*+-|^$\\.&~# \t\n\r\v\f";

    /// <summary>The translation of each escape outside a character class that .NET reads differently.</summary>
    private static readonly Dictionary<char, string> EscapesOutsideClass = new()
    {
        ['s'] = "[" + SpaceClass + "]",
        ['S'] = "[^" + SpaceClass + "]",
        ['w'] = "[" + WordClass + "]",
        ['W'] = "[^" + WordClass + "]",
        ['b'] = "(?:(?<=[" + WordClass + "])(?![" + WordClass + "])|(?<![" + WordClass + "])(?=[" + WordClass + "]))",
        ['B'] = "(?:(?<=[" + WordClass + "])(?=[" + WordClass + "])|(?<![" + WordClass + "])(?![" + WordClass + "]))",
    };

    /// <summary>The translation of each escape inside a character class that .NET reads differently.</summary>
    private static readonly Dictionary<char, string> EscapesInsideClass = new()
    {
        ['s'] = SpaceClass,
        ['w'] = WordClass,
    };

    /// <summary>CPython 3.14 <c>re.escape</c>: backslashes each character of <c>_special_chars_map</c>.</summary>
    /// <param name="text">The text to escape.</param>
    /// <returns>The text with each special character backslashed.</returns>
    public static string Escape(string text)
    {
        StringBuilder escaped = new(text.Length * 2);
        foreach (char character in text)
        {
            if (SpecialCharacters.Contains(character, StringComparison.Ordinal))
            {
                escaped.Append('\\');
            }

            escaped.Append(character);
        }

        return escaped.ToString();
    }

    /// <summary>Translates a Python pattern to a .NET pattern that matches the same text and numbers its groups alike.</summary>
    /// <param name="pattern">The Python pattern, as parsedatetime builds it.</param>
    /// <returns>The .NET pattern.</returns>
    public static string ToDotNet(string pattern) => new Translation(pattern).Run();

    /// <summary>One translation's position, output and state.</summary>
    private sealed class Translation(string pattern)
    {
        private readonly StringBuilder output = new(pattern.Length * 2);
        private int position;
        private int groupCount;
        private bool inClass;

        /// <summary>Translates the whole pattern.</summary>
        /// <returns>The .NET pattern.</returns>
        public string Run()
        {
            while (position < pattern.Length)
            {
                if (inClass)
                {
                    TranslateInsideClass();
                }
                else
                {
                    TranslateOutsideClass();
                }
            }

            return output.ToString();
        }

        /// <summary>Translates one token outside a character class.</summary>
        private void TranslateOutsideClass()
        {
            char character = pattern[position];
            switch (character)
            {
                case '\\':
                    TranslateEscape(EscapesOutsideClass);
                    break;
                case '[':
                    OpenClass();
                    break;
                case '(':
                    TranslateGroupOpening();
                    break;
                default:
                    output.Append(character);
                    position++;
                    break;
            }
        }

        /// <summary>Translates one token inside a character class.</summary>
        private void TranslateInsideClass()
        {
            char character = pattern[position];
            if (character == '\\')
            {
                TranslateEscape(EscapesInsideClass);
                return;
            }

            inClass = character != ']';
            output.Append(character);
            position++;
        }

        /// <summary>Translates a backslash and the character after it through <paramref name="map"/>.</summary>
        private void TranslateEscape(Dictionary<char, string> map)
        {
            char escaped = pattern[position + 1];
            output.Append(map.TryGetValue(escaped, out string? translated)
                ? translated
                : "\\" + escaped);
            position += 2;
        }

        /// <summary>Opens a character class; a <c>]</c> first in it, after any <c>^</c>, is literal.</summary>
        private void OpenClass()
        {
            output.Append('[');
            position++;
            inClass = true;
            if (pattern[position] == '^')
            {
                output.Append('^');
                position++;
            }

            if (pattern[position] == ']')
            {
                output.Append(@"\]");
                position++;
            }
        }

        /// <summary>Translates an opening parenthesis and the group syntax after it.</summary>
        private void TranslateGroupOpening()
        {
            string rest = pattern[position..];
            if (rest.StartsWith("(?P<", StringComparison.Ordinal))
            {
                groupCount++;
                output.Append("(?<");
                position += 4;
            }
            else if (rest.StartsWith("(?P=", StringComparison.Ordinal) || rest.StartsWith("(?(", StringComparison.Ordinal))
            {
                CopyThroughClosingParenthesis(rest);
            }
            else if (rest.StartsWith("(?", StringComparison.Ordinal))
            {
                output.Append("(?");
                position += 2;
            }
            else
            {
                groupCount++;
                output.Append("(?<g").Append(groupCount).Append('>');
                position++;
            }
        }

        /// <summary>
        /// Copies a conditional's <c>(?(name)</c> as it is, or writes a back reference
        /// <c>(?P=name)</c> as <c>\k&lt;name&gt;</c>.
        /// </summary>
        private void CopyThroughClosingParenthesis(string rest)
        {
            int end = rest.IndexOf(')', StringComparison.Ordinal);
            string name = rest[4..end];
            output.Append(rest[2] == 'P' ? @"\k<" + name + ">" : rest[..(end + 1)]);
            position += end + 1;
        }
    }
}
