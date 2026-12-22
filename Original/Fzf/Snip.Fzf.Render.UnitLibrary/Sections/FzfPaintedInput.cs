using Snip.Fzf.Terminal.Output;

namespace Snip.Fzf.Render.Sections;

/// <summary>What <see cref="FzfInputPainter"/> leaves for the rest of the frame and for the next one.</summary>
/// <param name="Cursor">Where the terminal's cursor goes, or null under <c>--no-input</c> or when the input has no room.</param>
/// <param name="HorizontalOffset">The runes scrolled off the query's left, for the next frame's <see cref="FzfInputView.HorizontalOffset"/>.</param>
/// <param name="EndColumn">The column after the query (or ghost text) an inline counter starts at, for <see cref="FzfInfoView.InputEndColumn"/>.</param>
public readonly record struct FzfPaintedInput(FrameCursor? Cursor, int HorizontalOffset, int EndColumn);
