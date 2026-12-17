using Snip.Eza.Render.Colours.Theme;

namespace Snip.Eza.Render.Colours.Scale;

/// <summary>The styles of a size cell's two spans: its number and its unit prefix.</summary>
/// <param name="Number">The style of the number, such as <c>1.0</c>.</param>
/// <param name="Unit">The style of the unit prefix, such as <c>k</c>; eza writes no unit for a size below a kilo.</param>
public sealed record SizeCellStyles(AnsiStyle Number, AnsiStyle Unit);
