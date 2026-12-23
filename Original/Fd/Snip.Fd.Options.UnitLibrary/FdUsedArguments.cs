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

    /// <summary>Forgets every use of an option, because a later one undid it.</summary>
    /// <param name="usageToken">The option's usage token.</param>
    public void Remove(string usageToken) => _ = _optionTokens.Remove(usageToken);

    /// <summary>Where an option stands among the used options.</summary>
    /// <param name="usageToken">The option's usage token.</param>
    /// <returns>Its position, or -1 when it was not used.</returns>
    public int PositionOf(string usageToken) => _optionTokens.IndexOf(usageToken);

    /// <summary>The usage line after <c>Usage: </c>, with the used arguments, as clap's error usage shows them.</summary>
    /// <param name="programName">The program name.</param>
    /// <returns>The line.</returns>
    public string UsageLine(string programName)
    {
        if (_optionTokens.Count == 0 && !PatternGiven)
        {
            return DefaultUsageLine(programName);
        }

        return UsageLineOf(programName, _optionTokens);
    }

    /// <summary>The usage line clap shows when one used option conflicts with another: the used arguments without the other.</summary>
    /// <param name="programName">The program name.</param>
    /// <param name="otherToken">The usage token of the option the first conflicts with.</param>
    /// <returns>The line.</returns>
    public string UsageLineWithout(string programName, string otherToken) =>
        UsageLineOf(programName, _optionTokens.Where(token => token != otherToken));

    /// <summary>The usage line clap shows when a required option is missing: that option, then the used arguments.</summary>
    /// <param name="programName">The program name.</param>
    /// <param name="requiredToken">The usage token of the missing option.</param>
    /// <returns>The line.</returns>
    public string UsageLineRequiring(string programName, string requiredToken) =>
        UsageLineOf(programName, [requiredToken, .. _optionTokens]);

    private string UsageLineOf(string programName, IEnumerable<string> optionTokens)
    {
        string pattern = PatternGiven ? "<pattern>" : "[pattern]";
        string paths = PathsGiven ? "<path>..." : "[path]...";
        return string.Join(' ', [programName, .. optionTokens, pattern, paths]);
    }

    /// <summary>The usage line with nothing used.</summary>
    /// <param name="programName">The program name.</param>
    /// <returns>The line.</returns>
    public static string DefaultUsageLine(string programName) => $"{programName} [OPTIONS] [pattern] [path]...";
}
