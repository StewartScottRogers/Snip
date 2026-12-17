namespace Snip.Fd.Options;

/// <summary>The arguments a parse has used so far, in the order clap's usage line lists them.</summary>
internal sealed class FdUsedArguments
{
    private readonly List<string> _optionTokens = [];

    /// <summary>Whether a pattern was given.</summary>
    public bool PatternGiven { get; set; }

    /// <summary>Whether a search path was given.</summary>
    public bool PathsGiven { get; set; }

    /// <summary>Records a use of an option.</summary>
    /// <param name="usageToken">The option's usage token.</param>
    /// <param name="movesOnRepeat">Whether a repeat moves it to the end.</param>
    public void Use(string usageToken, bool movesOnRepeat)
    {
        if (movesOnRepeat)
        {
            _optionTokens.Remove(usageToken);
        }

        if (!_optionTokens.Contains(usageToken))
        {
            _optionTokens.Add(usageToken);
        }
    }

    /// <summary>The usage line after <c>Usage: </c>, with the used arguments, as clap's error usage shows them.</summary>
    /// <param name="programName">The program name.</param>
    /// <returns>The line.</returns>
    public string UsageLine(string programName)
    {
        if (_optionTokens.Count == 0 && !PatternGiven)
        {
            return DefaultUsageLine(programName);
        }

        string pattern = PatternGiven ? "<pattern>" : "[pattern]";
        string paths = PathsGiven ? "<path>..." : "[path]...";
        return string.Join(' ', [programName, .. _optionTokens, pattern, paths]);
    }

    /// <summary>The usage line with nothing used.</summary>
    /// <param name="programName">The program name.</param>
    /// <returns>The line.</returns>
    public static string DefaultUsageLine(string programName) => $"{programName} [OPTIONS] [pattern] [path]...";
}
