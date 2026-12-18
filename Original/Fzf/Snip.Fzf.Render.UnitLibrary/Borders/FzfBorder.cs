using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Borders;

/// <summary>A section's border: its style, its characters' set, its colours and its label.</summary>
/// <param name="Style">The border style (<c>--border</c>, <c>--list-border</c> and the like).</param>
/// <param name="Unicode">Whether it is drawn with Unicode characters (<c>--unicode</c>, the default) rather than ASCII.</param>
/// <param name="CellStyle">The style its characters are drawn in (<c>FzfStyles.Border</c> and the like).</param>
/// <param name="Label">Its label, or null for none.</param>
public sealed record FzfBorder(FzfBorderStyle Style, bool Unicode, CellStyle CellStyle, FzfBorderLabel? Label = null);
