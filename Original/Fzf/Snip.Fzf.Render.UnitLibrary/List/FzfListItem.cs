using System.Collections.ObjectModel;
using Snip.Fzf.Terminal.Ansi;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.List;

/// <summary>One result as the list draws it: its shown text, its <c>--ansi</c> colours, where the query matched it and whether it is marked.</summary>
/// <param name="Text">The shown text, without colour codes; tabs are expanded when drawn.</param>
public sealed record FzfListItem(string Text)
{
    /// <summary>The stretches of the text its colour codes styled, in order.</summary>
    public IReadOnlyList<FzfColourSpan> Colours { get; init; } = [];

    /// <summary>
    /// The matched runes' indices, as the matcher gives them, or <see langword="null"/> when the query is empty (fzf's
    /// <c>pos == nil</c>, when <c>--keep-right</c> shows the line's right end).
    /// </summary>
    public IReadOnlyList<int>? MatchPositions { get; init; }

    /// <summary>The <c>--nth</c> fields' text without their trailing white space, which the <c>nth</c> colour styles.</summary>
    public IReadOnlyList<FzfRuneRange> NthRanges { get; init; } = [];

    /// <summary>Whether the result is marked (<c>--multi</c>).</summary>
    public bool IsSelected { get; init; }

    /// <summary>
    /// The backgrounds that fill the rest of a line after <c>ESC[K</c> (<c>--ansi</c>), by the rune index after the line's
    /// last character, its line feed included (fzf's <c>FullBg</c> markers).
    /// </summary>
    public IReadOnlyDictionary<int, TerminalColour> LineFills { get; init; } = ReadOnlyDictionary<int, TerminalColour>.Empty;

    /// <summary>
    /// A result from text carrying colour codes, as <c>--ansi</c> shows it: the escape sequences removed, their colours kept
    /// as <see cref="Colours"/> and their fills as <see cref="LineFills"/>.
    /// </summary>
    /// <param name="coloredText">The text with its escape sequences.</param>
    /// <returns>The item.</returns>
    public static FzfListItem FromAnsi(string coloredText) => FromAnsi(coloredText, FzfAnsiState.None);

    /// <summary>The same for a line that begins in the colours and attributes the lines before it left open.</summary>
    /// <param name="coloredText">The text with its escape sequences.</param>
    /// <param name="atStart">What is set where the text begins.</param>
    /// <returns>The item.</returns>
    public static FzfListItem FromAnsi(string coloredText, FzfAnsiState atStart)
    {
        ArgumentNullException.ThrowIfNull(coloredText);
        return FzfAnsiTextReader.Read(coloredText, atStart);
    }

    /// <summary>What fills the rest of the line ending at <paramref name="lineEnd"/>, or <see langword="null"/> when no <c>ESC[K</c> does.</summary>
    /// <param name="lineEnd">The rune index after the line's last character.</param>
    /// <returns>The fill's style.</returns>
    internal CellStyle? FillAt(int lineEnd) =>
        LineFills.TryGetValue(lineEnd, out TerminalColour background) ? new CellStyle(TerminalColour.Default, background, CellAttributes.None) : null;
}
