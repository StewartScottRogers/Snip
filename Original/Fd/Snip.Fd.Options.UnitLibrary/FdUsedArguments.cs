namespace Snip.Fd.Options;

/// <summary>The arguments a parse has used so far, in the order clap's usage line lists them.</summary>
internal sealed class FdUsedArguments
{
    /// <summary>What clap calls the search paths in an error. They are used like an option, so that what is given first is known.</summary>
    public const string PathsToken = "[path]...";

    private readonly List<string> _tokens = [];

    /// <summary>The usage tokens of what was used, in order.</summary>
    public IReadOnlyList<string> Tokens => _tokens;

    /// <summary>Whether a pattern was given.</summary>
    public bool PatternGiven { get; set; }

    /// <summary>Records a use of an option or of the search paths.</summary>
    /// <param name="usageToken">The option's usage token, or <see cref="PathsToken"/>.</param>
    /// <param name="movesOnRepeat">Whether a repeat moves it to the end.</param>
    public void Use(string usageToken, bool movesOnRepeat)
    {
        if (movesOnRepeat)
        {
            _tokens.Remove(usageToken);
        }

        if (!_tokens.Contains(usageToken))
        {
            _tokens.Add(usageToken);
        }
    }

    /// <summary>Forgets every use of an option, because a later one undid it.</summary>
    /// <param name="usageToken">The option's usage token.</param>
    public void Remove(string usageToken) => _ = _tokens.Remove(usageToken);

    /// <summary>Where an argument stands among the used ones.</summary>
    /// <param name="usageToken">The option's usage token, or <see cref="PathsToken"/>.</param>
    /// <returns>Its position, or -1 when it was not used.</returns>
    public int PositionOf(string usageToken) => _tokens.IndexOf(usageToken);

    /// <summary>The usage line after <c>Usage: </c>, with the used arguments, as clap's error usage shows them.</summary>
    /// <param name="programName">The program name.</param>
    /// <returns>The line.</returns>
    public string UsageLine(string programName)
    {
        if (_tokens.Count == 0 && !PatternGiven)
        {
            return DefaultUsageLine(programName);
        }

        return UsageLineOf(programName, _tokens);
    }

    /// <summary>The usage line clap shows when one used argument conflicts with others: the used arguments without the others.</summary>
    /// <param name="programName">The program name.</param>
    /// <param name="otherTokens">The usage tokens of the arguments the first conflicts with.</param>
    /// <param name="requiredToken">The usage token of an option that is required and not used, which clap lists first, or <see langword="null"/>.</param>
    /// <returns>The line.</returns>
    public string UsageLineWithout(string programName, IReadOnlyList<string> otherTokens, string? requiredToken)
    {
        IEnumerable<string> tokens = _tokens.Where(token => !otherTokens.Contains(token));
        return UsageLineOf(programName, requiredToken is null ? tokens : tokens.Prepend(requiredToken));
    }

    /// <summary>The usage line clap shows when a required option is missing: that option, then the used arguments.</summary>
    /// <param name="programName">The program name.</param>
    /// <param name="requiredToken">The usage token of the missing option.</param>
    /// <returns>The line.</returns>
    public string UsageLineRequiring(string programName, string requiredToken) =>
        UsageLineOf(programName, [requiredToken, .. _tokens]);

    private string UsageLineOf(string programName, IEnumerable<string> tokens)
    {
        List<string> options = [.. tokens];
        string pattern = PatternGiven ? "<pattern>" : "[pattern]";
        string paths = options.Remove(PathsToken) ? "<path>..." : PathsToken;
        return string.Join(' ', [programName, .. options, pattern, paths]);
    }

    /// <summary>The usage line with nothing used.</summary>
    /// <param name="programName">The program name.</param>
    /// <returns>The line.</returns>
    public static string DefaultUsageLine(string programName) => $"{programName} [OPTIONS] [pattern] [path]...";
}
