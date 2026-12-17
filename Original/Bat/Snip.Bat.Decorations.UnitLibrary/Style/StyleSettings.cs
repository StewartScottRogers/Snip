namespace Snip.Bat.Decorations.Style;

/// <summary>
/// The settings bat's decorated printer lays every input out with.
/// </summary>
/// <param name="Components">The style components to draw.</param>
/// <param name="TerminalWidth">The width in columns (see <see cref="Style.TerminalWidth"/>).</param>
/// <param name="Wrapping">How long lines are laid out.</param>
/// <param name="ShowNonprintable">Whether <c>-A</c> is on: binary content is then shown and framed as text.</param>
public sealed record StyleSettings(StyleComponent Components, int TerminalWidth, WrappingMode Wrapping, bool ShowNonprintable);
