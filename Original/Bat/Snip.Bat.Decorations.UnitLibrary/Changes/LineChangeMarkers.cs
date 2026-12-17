using Snip.Bat.Decorations.Style;

namespace Snip.Bat.Decorations.Changes;

/// <summary>
/// bat 0.27.0's <c>changes</c> column for one input: <c>+</c> added (green), <c>~</c> modified (yellow),
/// <c>‾</c> removed above the first line and <c>_</c> removed below a line (red), a space for an unchanged line.
/// </summary>
/// <param name="changes">Each changed line's number (from 1) and change.</param>
public sealed class LineChangeMarkers(IReadOnlyDictionary<int, LineChange> changes) : ILineChangeMarkers
{
    private const string AnsiReset = "\u001b[0m";

    /// <summary>
    /// Returns the markers for an input's changes, or <see langword="null"/> when bat leaves the column out:
    /// for a file outside a repository, untracked, binary or unchanged.
    /// </summary>
    /// <param name="changes">The changes from <see cref="GitLineChanges.Read"/>.</param>
    /// <returns>The markers, or <see langword="null"/>.</returns>
    public static LineChangeMarkers? ForColumn(IReadOnlyDictionary<int, LineChange>? changes) =>
        changes is { Count: > 0 } ? new LineChangeMarkers(changes) : null;

    /// <summary>Returns a change's glyph.</summary>
    /// <param name="change">The change.</param>
    /// <returns>One column of text.</returns>
    public static string Glyph(LineChange change) => change switch
    {
        LineChange.Added => "+",
        LineChange.RemovedAbove => "‾",
        LineChange.RemovedBelow => "_",
        _ => "~",
    };

    /// <summary>Returns the ANSI escape that starts a change's colour with <c>--color=always</c>.</summary>
    /// <param name="change">The change.</param>
    /// <returns>Green for added, yellow for modified, red for removed.</returns>
    public static string AnsiColour(LineChange change) => change switch
    {
        LineChange.Added => "\u001b[32m",
        LineChange.Modified => "\u001b[33m",
        _ => "\u001b[31m",
    };

    /// <inheritdoc/>
    public string MarkerFor(int lineNumber) =>
        changes.TryGetValue(lineNumber, out LineChange change) ? Glyph(change) : " ";

    /// <summary>
    /// Returns the marker for a line wrapped in its colour, as bat writes it with <c>--color=always</c>.
    /// </summary>
    /// <param name="lineNumber">The line's number, from 1.</param>
    /// <returns>The coloured marker, or a plain space when the line is unchanged.</returns>
    public string ColouredMarkerFor(int lineNumber) =>
        changes.TryGetValue(lineNumber, out LineChange change) ? AnsiColour(change) + Glyph(change) + AnsiReset : " ";
}
