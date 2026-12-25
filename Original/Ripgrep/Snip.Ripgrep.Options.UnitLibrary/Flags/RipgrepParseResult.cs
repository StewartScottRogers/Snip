namespace Snip.Ripgrep.Options.Flags;

/// <summary>The outcome of parsing ripgrep's config file and command line.</summary>
/// <param name="Settings">The settings, or <see langword="null"/> when the parse failed.</param>
/// <param name="Messages">Lines for stderr that do not stop the search, such as a config file that could not be read.</param>
/// <param name="Error">The error line for stderr when the parse failed, starting <c>rg: </c>; otherwise <see langword="null"/>.</param>
public sealed record RipgrepParseResult(RipgrepSettings? Settings, IReadOnlyList<string> Messages, string? Error)
{
    /// <summary>2 when the parse failed, as ripgrep exits; <see langword="null"/> when it succeeded.</summary>
    public int? ExitCode => Error is null ? null : 2;

    /// <summary>The line of advice ripgrep writes after <see cref="Error"/>; <see langword="null"/> for none.</summary>
    public string? Advice { get; init; }

    /// <summary>What became of the config file; <see langword="null"/> when the command line itself is wrong or asks only for the help or the version.</summary>
    public RipgrepConfigStage? Config { get; init; }

    /// <summary>
    /// The settings that lack only a pattern when that is the error; otherwise <see langword="null"/>. ripgrep finds
    /// this error later than the others, after its first log message about the search.
    /// </summary>
    public RipgrepSettings? SettingsWithoutPattern { get; init; }
}
