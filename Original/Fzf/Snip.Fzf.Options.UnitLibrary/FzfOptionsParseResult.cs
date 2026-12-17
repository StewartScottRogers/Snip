namespace Snip.Fzf.Options;

/// <summary>The outcome of parsing fzf's options: the options, or fzf's error message.</summary>
/// <param name="Options">The parsed options, or <see langword="null"/> when parsing failed.</param>
/// <param name="ErrorMessage">fzf's one-line error message (without a newline), or <see langword="null"/>.</param>
public sealed record FzfOptionsParseResult(FzfOptions? Options, string? ErrorMessage)
{
    /// <summary>fzf's exit code for an option error.</summary>
    public const int ErrorExitCode = 2;
}
