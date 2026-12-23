using System.Globalization;
using Snip.Conformance.PseudoTerminal;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Fzf.Interactive;

/// <summary>
/// Waits for the states of the finder's screen that a <see cref="PtyScript"/> goes on from, read in fzf's default
/// colours for a 256-colour terminal. fzf draws the prompt, the count and the list at different moments, so a script
/// waits for the last change its keys cause before it ends the finder; else the last screen depends on timing.
/// </summary>
internal static class FzfScreenWaits
{
    // The first two columns are the pointer and the marker.
    private const int CandidateColumn = 2;

    private static readonly TerminalColour CurrentLineBackground = TerminalColour.FromAnsi(236);

    private static readonly TerminalColour MatchedCharacter = TerminalColour.FromAnsi(108);

    private static readonly TerminalColour MatchedCharacterOnCurrentLine = TerminalColour.FromAnsi(151);

    /// <summary>Waits until all input is read, so no spinner turns, and the info line counts this.</summary>
    /// <param name="script">The script.</param>
    /// <param name="count">The count as fzf writes it, such as <c>2/5</c>, or <c>2/5 (1)</c> with <c>--multi</c>.</param>
    /// <returns>The same script.</returns>
    public static PtyScript WaitForCount(this PtyScript script, string count) => script.WaitForText($"  {count} ─");

    /// <summary>Waits until the cursor is on a candidate.</summary>
    /// <param name="script">The script.</param>
    /// <param name="candidate">The candidate's whole text.</param>
    /// <returns>The same script.</returns>
    public static PtyScript WaitForCurrentLine(this PtyScript script, string candidate) => script.WaitForScreen(
        frame => Enumerable.Range(0, frame.Size.Rows).Any(row =>
            frame[row, CandidateColumn].Style.Background == CurrentLineBackground
            && frame.RowText(row)[CandidateColumn..].StartsWith(candidate + " ", StringComparison.Ordinal)),
        $"'{candidate}' as the current line");

    /// <summary>Waits until the list shows this many characters as matched by the query, over all its lines.</summary>
    /// <param name="script">The script.</param>
    /// <param name="count">The number of characters.</param>
    /// <returns>The same script.</returns>
    public static PtyScript WaitForMatchedCharacters(this PtyScript script, int count) => script.WaitForScreen(
        frame => CountMatchedCharacters(frame) == count,
        string.Create(CultureInfo.InvariantCulture, $"{count} matched characters"));

    /// <summary>
    /// Waits until the preview shows this text and its command has ended. While the command runs, what it has printed is
    /// always drawn with a spinner beside it, so the text without one is what the finder drew at the command's end.
    /// </summary>
    /// <param name="script">The script, which has waited for the end of the input, whose spinner looks the same.</param>
    /// <param name="text">The text, which the screen does not yet show for another reason.</param>
    /// <returns>The same script.</returns>
    public static PtyScript WaitForEndedPreview(this PtyScript script, string text) => script.WaitForScreen(
        frame =>
        {
            string[] rows = [.. Enumerable.Range(0, frame.Size.Rows).Select(frame.RowText)];
            return rows.Any(row => row.Contains(text, StringComparison.Ordinal))
                && !rows.Any(row => row.Any(character => character is >= '\u2800' and <= '\u28ff'));
        },
        $"'{text}' in a preview whose command has ended");

    private static int CountMatchedCharacters(ScreenFrame frame) =>
        (from row in Enumerable.Range(0, frame.Size.Rows)
         from column in Enumerable.Range(CandidateColumn, frame.Size.Columns - CandidateColumn)
         let colour = frame[row, column].Style.Foreground
         where colour == MatchedCharacter || colour == MatchedCharacterOnCurrentLine
         select column).Count();
}
