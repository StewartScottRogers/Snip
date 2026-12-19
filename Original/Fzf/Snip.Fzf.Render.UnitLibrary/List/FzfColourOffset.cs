using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.List;

/// <summary>fzf's <c>colorOffset</c>: a stretch of a line's runes drawn in one style, and whether it is part of the match.</summary>
/// <param name="Start">The first rune's index.</param>
/// <param name="End">The index after the last rune.</param>
/// <param name="Style">The style.</param>
/// <param name="IsMatch">Whether the stretch is matched text.</param>
internal readonly record struct FzfColourOffset(int Start, int End, CellStyle Style, bool IsMatch)
{
    /// <summary>The same stretch <paramref name="runes"/> runes further left.</summary>
    public FzfColourOffset ShiftedLeft(int runes) => this with { Start = Start - runes, End = End - runes };
}
