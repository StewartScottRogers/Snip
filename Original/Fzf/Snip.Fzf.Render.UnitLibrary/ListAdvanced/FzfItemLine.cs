using System.Text;
using Snip.Fzf.Render.List;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary>One line of a result, ready to be fitted in its columns.</summary>
/// <param name="Text">The line's text, without the line feed that ends it.</param>
/// <param name="Stretches">Its styled stretches, counted from its start.</param>
/// <param name="Split">Where its frozen parts are.</param>
/// <param name="IsContinued">Whether it continues a wrapped line, so it starts with the wrap sign.</param>
/// <param name="Fill">What <c>ESC[K</c> fills the rest of it with, or <see langword="null"/>; it wins over the highlight.</param>
internal sealed record FzfItemLine(Rune[] Text, IReadOnlyList<FzfColourOffset> Stretches, FzfFreezeSplit Split, bool IsContinued, CellStyle? Fill);
