using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Render.Borders;

namespace Snip.Fzf.Render.Layout;

/// <summary>One section of fzf's screen, as fzf 0.76.0's <c>resizeWindows</c> places its two windows.</summary>
/// <param name="Window">
/// The section's rectangle with its border, which <see cref="FzfBorderPainter"/> draws around (fzf's border window:
/// <c>wborder</c>, <c>inputBorder</c>, <c>headerBorder</c>, <c>pborder</c> and the like). For an inline header or
/// footer, its lines and the separator line between it and the list.
/// </param>
/// <param name="Content">
/// The rectangle the section's text is drawn in (fzf's inner window: <c>window</c>, <c>inputWindow</c>,
/// <c>pwindow</c> and the like). It can differ from the border's inside: fzf runs a header or input one column into
/// its right side, keeps a column free for the preview's scrollbar, and never makes a header wider than the list.
/// </param>
/// <param name="Border">The border style drawn around <paramref name="Window"/>, as fzf resolved it.</param>
public sealed record FzfSection(FzfRectangle Window, FzfRectangle Content, FzfBorderStyle Border);
