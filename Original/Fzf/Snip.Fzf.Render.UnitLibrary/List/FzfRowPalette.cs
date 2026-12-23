using Snip.Fzf.Options.Typed.Theme;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.List;

/// <summary>The styles one line's text is drawn in, as <c>printItem</c> chooses them for <c>printHighlighted</c>.</summary>
/// <param name="Base">The text's style (<c>colBase</c>).</param>
/// <param name="Match">The matched text's style (<c>colMatch</c>).</param>
/// <param name="NthBase">The <c>--nth</c> fields' style (<c>nthBase</c>).</param>
/// <param name="NthOverColours">The attributes laid over a coloured match in an <c>--nth</c> field.</param>
/// <param name="StylesNth">Whether the <c>--nth</c> fields are styled apart from the rest of the line.</param>
/// <param name="Colored">Whether <c>--ansi</c> colours are shown, not only their attributes.</param>
internal sealed record FzfRowPalette(CellStyle Base, CellStyle Match, CellStyle NthBase, FzfTextAttributes NthOverColours, bool StylesNth, bool Colored)
{
    /// <summary>What replaces the <c>--ansi</c> colours where the theme strips them; nothing by default.</summary>
    public FzfStrippedStyles Stripped { get; init; }
}
