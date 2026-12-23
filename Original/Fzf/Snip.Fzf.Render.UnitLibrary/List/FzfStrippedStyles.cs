using Snip.Fzf.Options.Typed.Theme;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.List;

/// <summary>
/// The styles that replace a line's <c>--ansi</c> colours where the theme strips them (<c>--color=fg:strip</c>), each
/// <see langword="null"/> where the colours are kept.
/// </summary>
/// <param name="Text">For text outside the match and the <c>--nth</c> fields.</param>
/// <param name="Nth">For the <c>--nth</c> fields.</param>
/// <param name="Match">For the matched text.</param>
internal readonly record struct FzfStrippedStyles(CellStyle? Text, CellStyle? Nth, CellStyle? Match)
{
    /// <summary><paramref name="style"/> when <paramref name="strips"/> is set, otherwise nothing.</summary>
    public static CellStyle? When(bool strips, CellStyle style) => strips ? style : null;

    /// <summary><paramref name="style"/> when colours are still stripped once <paramref name="over"/> is merged over an element that had <paramref name="stripped"/>.</summary>
    public static CellStyle? After(CellStyle? stripped, FzfTextAttributes over, CellStyle style) =>
        When(FzfStyleMerge.MergeStrip(stripped is not null, over), style);
}
