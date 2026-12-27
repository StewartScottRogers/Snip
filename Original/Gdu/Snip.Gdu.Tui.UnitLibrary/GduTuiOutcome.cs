namespace Snip.Gdu.Tui;

/// <summary>How a run of the terminal UI ended.</summary>
public sealed record GduTuiOutcome
{
    /// <summary>Gets why the UI could not start, or <see langword="null"/> when it ran.</summary>
    public string? Error { get; init; }

    /// <summary>Gets a value indicating whether the UI ended because its terminal could no longer be read or written.</summary>
    public bool HasLostTerminal { get; init; }

    /// <summary>
    /// Gets the lines to print on standard output, in order: what the keys asked to print after quitting, then the
    /// path of the listed directory for the Q key. They may hold control characters.
    /// </summary>
    public IReadOnlyList<string> PrintedLines { get; init; } = [];

    /// <summary>Gets a value indicating whether gdu clears the terminal's progress indicator on standard error as it quits; it does not for Ctrl+C in the listing.</summary>
    public bool ClearsProgressIndicator { get; init; }
}
