using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Csvkit.Agate.Types.Strptime;

/// <summary>
/// CPython 3.14's <c>_strptime.TimeRE</c> (<c>Lib/_strptime.py</c> lines 340-492): the regular
/// expression, in Python's <c>re</c> syntax, each format directive stands for in the C locale.
/// </summary>
internal sealed class StrptimeTimeRE
{
    private readonly Dictionary<string, string> directives;

    /// <summary>Ports <c>TimeRE.__init__</c>: builds every directive's expression for the locale.</summary>
    /// <param name="localeTime">The locale, whose time zone names <c>%Z</c> matches.</param>
    public StrptimeTimeRE(StrptimeLocaleTime localeTime)
    {
        LocaleTime = localeTime;
        directives = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["d"] = @"(?P<d>3[0-1]|[1-2]\d|0[1-9]|[1-9]| [1-9])",
            ["f"] = @"(?P<f>[0-9]{1,6})",
            ["H"] = @"(?P<H>2[0-3]|[0-1]\d|\d| \d)",
            ["k"] = @"(?P<H>2[0-3]|[0-1]\d|\d| \d)",
            ["I"] = @"(?P<I>1[0-2]|0[1-9]|[1-9]| [1-9])",
            ["l"] = @"(?P<I>1[0-2]|0[1-9]|[1-9]| [1-9])",
            ["G"] = @"(?P<G>\d\d\d\d)",
            ["j"] = @"(?P<j>36[0-6]|3[0-5]\d|[1-2]\d\d|0[1-9]\d|00[1-9]|[1-9]\d|0[1-9]|[1-9])",
            ["m"] = @"(?P<m>1[0-2]|0[1-9]|[1-9])",
            ["M"] = @"(?P<M>[0-5]\d|\d)",
            ["S"] = @"(?P<S>6[0-1]|[0-5]\d|\d)",
            ["U"] = @"(?P<U>5[0-3]|[0-4]\d|\d)",
            ["w"] = @"(?P<w>[0-6])",
            ["u"] = @"(?P<u>[1-7])",
            ["V"] = @"(?P<V>5[0-3]|0[1-9]|[1-4]\d|\d)",
            ["y"] = @"(?P<y>\d\d)",
            ["Y"] = @"(?P<Y>\d\d\d\d)",
            ["z"] = @"(?P<z>[+-]\d\d:?[0-5]\d(:?[0-5]\d(\.\d{1,6})?)?|(?-i:Z))",
            ["A"] = SeqToRE(StrptimeLocaleTime.FullWeekdays, "A"),
            ["a"] = SeqToRE(StrptimeLocaleTime.AbbreviatedWeekdays, "a"),
            ["B"] = SeqToRE(StrptimeLocaleTime.FullMonths.Skip(1), "B"),
            ["b"] = SeqToRE(StrptimeLocaleTime.AbbreviatedMonths.Skip(1), "b"),
            ["p"] = SeqToRE(StrptimeLocaleTime.AmPm, "p"),
            ["Z"] = SeqToRE(localeTime.NoSavingZones.Concat(localeTime.SavingZones).Distinct(StringComparer.Ordinal), "Z"),
            ["%"] = "%",
        };

        // LC_alt_digits is () in the C locale, not None, so each %O directive is __seqToRE of an
        // empty slice, which returns ''.
        foreach (string alternative in (string[])["Od", "Om", "Ow", "Oy", "OC", "OH", "OI", "OM", "OS"])
        {
            directives[alternative] = SeqToRE([], alternative[1..]);
        }

        directives["e"] = directives["d"];
        directives["Oe"] = directives["Od"];
        directives["P"] = directives["p"];
        directives["Op"] = directives["p"];
        directives["W"] = directives["U"].Replace('U', 'W');
        directives["T"] = Pattern("%H:%M:%S");
        directives["R"] = Pattern("%H:%M");
        directives["r"] = Pattern(StrptimeLocaleTime.TimeAmPmFormat);
        directives["X"] = Pattern(StrptimeLocaleTime.TimeFormat);
        directives["x"] = Pattern(StrptimeLocaleTime.DateFormat);
        directives["c"] = Pattern(StrptimeLocaleTime.DateTimeFormat);
    }

    /// <summary>Gets the locale the expressions were built for (<c>TimeRE.locale_time</c>).</summary>
    public StrptimeLocaleTime LocaleTime { get; }

    /// <summary>
    /// Ports <c>TimeRE.pattern</c>: escapes the format's regular expression characters, turns each run
    /// of whitespace into <c>\s+</c>, an apostrophe into <c>['\u02bc]</c>, and each directive into its
    /// expression.
    /// </summary>
    /// <param name="format">The <c>strptime</c> format.</param>
    /// <returns>The expression in Python's <c>re</c> syntax.</returns>
    /// <exception cref="KeyNotFoundException">A directive has no expression; its key is the message.</exception>
    public string Pattern(string format)
    {
        string escaped = Escape(format, RegexSpecialCharacters);
        escaped = ReplaceWhiteSpaceRuns(escaped);
        escaped = escaped.Replace("'", "['\u02bc]", StringComparison.Ordinal);
        return ReplaceDirectives(escaped);
    }

    /// <summary>
    /// Ports <c>re_sub(r'%[-_0^#]*[0-9]*([OE]?\\?.?)', repl, format)</c>: each <c>%</c>, its flags
    /// and width skipped, and the directive after them (an <c>O</c> or <c>E</c>, a backslash, then one
    /// code point, each optional) replaced by its expression. No newline is left to stop <c>.</c>: the
    /// whitespace runs are already <c>\s+</c>.
    /// </summary>
    private string ReplaceDirectives(string text)
    {
        StringBuilder builder = new(text.Length * 4);
        int index = 0;
        while (index < text.Length)
        {
            if (text[index] != '%')
            {
                builder.Append(text[index++]);
                continue;
            }

            index = SkipWhile(text, index + 1, "-_0^#");
            index = SkipWhile(text, index, "0123456789");
            int start = index;
            index = SkipOne(text, index, "OE");
            index = SkipOne(text, index, "\\");
            index = index < text.Length ? index + (char.IsSurrogatePair(text, index) ? 2 : 1) : index;
            builder.Append(Lookup(text[start..index]));
        }

        return builder.ToString();
    }

    private static int SkipWhile(string text, int index, string characters)
    {
        while (index < text.Length && characters.Contains(text[index], StringComparison.Ordinal))
        {
            index++;
        }

        return index;
    }

    private static int SkipOne(string text, int index, string characters) =>
        index < text.Length && characters.Contains(text[index], StringComparison.Ordinal) ? index + 1 : index;

    /// <summary>Puts a backslash before each character of <paramref name="text"/> found in <paramref name="special"/>.</summary>
    private static string Escape(string text, string special)
    {
        StringBuilder builder = new(text.Length * 2);
        foreach (char character in text)
        {
            builder.Append(special.Contains(character, StringComparison.Ordinal) ? "\\" : string.Empty).Append(character);
        }

        return builder.ToString();
    }

    /// <summary>
    /// Ports <c>TimeRE.compile</c> with <c>_regex_cache</c>: the format's pattern compiled
    /// case-insensitively, kept for the next call with the same format.
    /// </summary>
    /// <param name="format">The <c>strptime</c> format.</param>
    /// <returns>The compiled expression and its named groups, left to right.</returns>
    /// <exception cref="KeyNotFoundException">A directive has no expression; its key is the message.</exception>
    public (Regex Expression, IReadOnlyList<string> GroupNames) Compile(string format) =>
        compiled.GetOrAdd(format, key => StrptimeRegex.Compile(Pattern(key)));

    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, (Regex Expression, IReadOnlyList<string> GroupNames)> compiled = new(StringComparer.Ordinal);

    /// <summary>Ports <c>self[format_char]</c>: a directive's expression, or <c>KeyError</c>.</summary>
    private string Lookup(string directive) =>
        directives.TryGetValue(directive, out string? expression) ? expression : throw new KeyNotFoundException(directive);

    /// <summary>
    /// Ports <c>re_sub(r'\s+', r'\\s+', format)</c>, where <c>\s</c> is <c>str.isspace()</c>.
    /// </summary>
    private static string ReplaceWhiteSpaceRuns(string text)
    {
        StringBuilder builder = new(text.Length);
        int index = 0;
        while (index < text.Length)
        {
            if (!Values.PythonStrings.IsWhiteSpace(text[index]))
            {
                builder.Append(text[index++]);
                continue;
            }

            builder.Append(@"\s+");
            while (index < text.Length && Values.PythonStrings.IsWhiteSpace(text[index]))
            {
                index++;
            }
        }

        return builder.ToString();
    }

    /// <summary>
    /// Ports <c>TimeRE.__seqToRE</c>: the values longest first, escaped as <c>re.escape</c> does, as
    /// alternatives of a group named after the directive; '' when every value is empty.
    /// </summary>
    private static string SeqToRE(IEnumerable<string> values, string directive)
    {
        List<string> sorted = [.. values.OrderByDescending(value => value.Length)];
        if (sorted.All(value => value.Length == 0))
        {
            return string.Empty;
        }

        return "(?P<" + directive + ">" + string.Join('|', sorted.Select(ReEscape)) + ")";
    }

    /// <summary>Ports <c>re.escape</c>: a backslash before each of <c>()[]{}?*+-|^$\.&amp;~# \t\n\r\v\f</c>.</summary>
    private static string ReEscape(string value) => Escape(value, ReSpecialCharacters);

    /// <summary>The characters <c>TimeRE.pattern</c>'s first <c>re_sub</c> escapes, <c>[\\.^$*+?\(\){}\[\]|]</c>.</summary>
    private const string RegexSpecialCharacters = "\\.^$*+?(){}[]|";

    /// <summary><c>re._special_chars_map</c>'s characters, which <c>re.escape</c> escapes.</summary>
    private const string ReSpecialCharacters = "()[]{}?*+-|^$\\.&~# \t\n\r\v\f";
}
