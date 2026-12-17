using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.Types.Strptime;

/// <summary>
/// Ports <c>re_compile(pattern, IGNORECASE)</c> in <c>TimeRE.compile</c> (<c>Lib/_strptime.py</c>
/// line 484) for the expressions <see cref="StrptimeTimeRE"/> writes: rewrites Python's
/// <c>(?P&lt;name&gt;</c> and <c>\s</c> for .NET, and raises <c>re.PatternError</c> where Python's
/// <c>Lib/re/_parser.py</c> (<c>State.opengroup</c>, line 94) refuses a group name used twice.
/// </summary>
internal sealed class StrptimeRegex
{
    private const string NamedGroupOpening = "(?P<";

    private readonly string pattern;
    private readonly StringBuilder translated;
    private readonly List<string> names = [];
    private readonly Dictionary<string, int> groupNumbers = new(StringComparer.Ordinal);
    private int groups;

    private StrptimeRegex(string pattern)
    {
        this.pattern = pattern;
        translated = new StringBuilder(pattern.Length + 8);
    }

    /// <summary>Compiles a pattern anchored where <c>Pattern.match</c> starts, at index 0.</summary>
    /// <param name="pattern">The pattern in Python's <c>re</c> syntax.</param>
    /// <returns>The compiled .NET expression and its named groups, left to right.</returns>
    /// <exception cref="PythonException">A group name is defined twice (<c>re.PatternError</c>).</exception>
    public static (Regex Expression, IReadOnlyList<string> GroupNames) Compile(string pattern)
    {
        StrptimeRegex translation = new(pattern);
        int index = 0;
        while (index < pattern.Length)
        {
            index = translation.TranslateAt(index);
        }

        Regex expression = new(@"\G(?:" + translation.translated.ToString() + ")", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return (expression, translation.names);
    }

    /// <summary>Translates the escape, group opening or character at <paramref name="index"/>.</summary>
    /// <returns>The index after it.</returns>
    private int TranslateAt(int index)
    {
        if (pattern[index] == '\\')
        {
            // Python's \s is str.isspace(), which also holds U+001C to U+001F.
            translated.Append(pattern[index + 1] == 's' ? @"[\s\x1c-\x1f]" : pattern.Substring(index, 2));
            return index + 2;
        }

        if (string.CompareOrdinal(pattern, index, NamedGroupOpening, 0, NamedGroupOpening.Length) == 0)
        {
            return OpenNamedGroup(index + NamedGroupOpening.Length);
        }

        // An unescaped '(' only opens a directive's group, so a character always follows it.
        groups += pattern[index] == '(' && pattern[index + 1] != '?' ? 1 : 0;
        translated.Append(pattern[index]);
        return index + 1;
    }

    /// <summary>Ports <c>State.opengroup(name)</c> for the group whose name starts at <paramref name="nameStart"/>.</summary>
    private int OpenNamedGroup(int nameStart)
    {
        string name = pattern[nameStart..pattern.IndexOf('>', nameStart)];
        groups++;
        if (groupNumbers.TryGetValue(name, out int earlier))
        {
            throw Redefinition(name, earlier, nameStart);
        }

        groupNumbers[name] = groups;
        names.Add(name);
        translated.Append("(?<").Append(name).Append('>');
        return nameStart + name.Length + 1;
    }

    /// <summary>
    /// Ports <c>redefinition of group name %r as group %d; was group %d</c>, raised by
    /// <c>source.error(err.msg, len(name) + 1)</c>, so its position is the name's, in code points.
    /// </summary>
    private PythonException Redefinition(string name, int earlier, int nameStart)
    {
        int position = pattern[..nameStart].EnumerateRunes().Count();
        return new PythonException(
            "re.PatternError",
            string.Create(CultureInfo.InvariantCulture, $"redefinition of group name {PythonText.Repr(name)} as group {groups}; was group {earlier} at position {position}"));
    }
}
