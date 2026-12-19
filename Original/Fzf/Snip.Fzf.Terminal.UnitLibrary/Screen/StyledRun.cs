using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Screen;

/// <summary>A stretch of text drawn in one style, as <see cref="SgrParser.Parse(string)"/> splits it.</summary>
/// <param name="Text">The text, with its escape sequences removed.</param>
/// <param name="Style">The style the SGR codes before it set.</param>
public readonly record struct StyledRun(string Text, CellStyle Style);
