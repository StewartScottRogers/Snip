namespace Snip.Ripgrep.Options.Flags;

/// <summary>The outcome of parsing ripgrep's config file and command line.</summary>
/// <param name="Settings">The settings, or <see langword="null"/> when the parse failed.</param>
/// <param name="Messages">Lines for stderr that do not stop the search, such as a config file that could not be read.</param>
/// <param name="Error">The error line for stderr when the parse failed, starting <c>rg: </c>; otherwise <see langword="null"/>.</param>
public sealed record RipgrepParseResult(RipgrepSettings? Settings, IReadOnlyList<string> Messages, string? Error)
{
    /// <summary>2 when the parse failed, as ripgrep exits; <see langword="null"/> when it succeeded.</summary>
    public int? ExitCode => Error is null ? null : 2;
}
