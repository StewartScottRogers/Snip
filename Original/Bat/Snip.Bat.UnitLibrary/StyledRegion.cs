using Snip.Bat.Themes.Engine;

namespace Snip.Bat;

/// <summary>A run of a line's text and the style the theme gives it.</summary>
/// <param name="Text">The text.</param>
/// <param name="Style">The style.</param>
internal readonly record struct StyledRegion(string Text, ThemeStyle Style);
