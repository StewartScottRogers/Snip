using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.List;

/// <summary>A stretch of a line's text that its <c>--ansi</c> colour codes styled, in runes as fzf counts them.</summary>
/// <param name="Range">The runes the style covers.</param>
/// <param name="Style">The style the colour codes set; a default colour means the line's own colour shows through.</param>
public readonly record struct FzfColourSpan(FzfRuneRange Range, CellStyle Style);
