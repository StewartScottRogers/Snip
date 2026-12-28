namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>Matches a text as <c>rg -P</c> does with a few options, and writes the result in one line.</summary>
internal static class Pcre2Run
{
    private const string FaultStart = "rg: PCRE2: error compiling pattern at offset ";

    /// <summary>Matches a text.</summary>
    /// <param name="options">rg's options, with a space between two. With <c>-r</c> the groups 1, 2 and n are written too.</param>
    /// <param name="pattern">The pattern.</param>
    /// <param name="text">The text.</param>
    /// <returns>Each match as <c>&lt;match&gt;</c>; for a pattern that is refused <c>!</c>, the offset and the reason.</returns>
    public static string Of(string options, string pattern, string text)
    {
        string[] set = options.Split(' ');
        string[] groups = set.Contains("-r") ? ["0", "1", "2", "n"] : ["0"];
        try
        {
            return string.Concat(RipgrepMatcher.Build(Read(set, pattern)).FindCaptures(text)
                .Select(match => $"<{string.Join('|', groups.Select(group => TextOf(match.FindGroup(group), text)))}>"));
        }
        catch (RipgrepPatternException exception)
        {
            return exception.ErrorText.Replace(FaultStart, "!", StringComparison.Ordinal).TrimEnd('\n');
        }
        catch (PatternSearchException exception)
        {
            return "?" + exception.Message;
        }
    }

    private static string TextOf(MatchSpan? span, string text) => span is MatchSpan found ? text.Substring(found.Index, found.Length) : string.Empty;

    private static MatcherOptions Read(string[] options, string pattern) => new()
    {
        Patterns = [pattern],
        Pcre2 = true,
        FixedStrings = options.Contains("-F"),
        WordRegexp = options.Contains("-w"),
        LineRegexp = options.Contains("-x"),
        Multiline = options.Contains("-U"),
        MultilineDotAll = options.Contains("--multiline-dotall"),
        NoUnicode = options.Contains("--no-unicode"),
        Case = options.Contains("-i") ? CaseMode.Insensitive : options.Contains("-S") ? CaseMode.Smart : CaseMode.Sensitive,
        LineTerminator = options.Contains("--crlf") ? LineTerminator.CarriageReturnLineFeed : LineTerminator.LineFeed,
    };
}
