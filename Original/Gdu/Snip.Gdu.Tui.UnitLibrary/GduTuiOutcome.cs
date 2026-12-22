namespace Snip.Gdu.Tui;

/// <summary>How a run of the terminal UI ended.</summary>
public sealed record GduTuiOutcome
{
    /// <summary>Gets why the UI could not start, or <see langword="null"/> when it ran.</summary>
    public string? Error { get; init; }

    /// <summary>Gets the path to print on standard output, which the Q key asks for, or <see langword="null"/>.</summary>
    public string? PrintedPath { get; init; }

    /// <summary>Gets a value indicating whether gdu clears the terminal's progress indicator on standard error as it quits.</summary>
    public bool ClearsProgressIndicator { get; init; }
}
