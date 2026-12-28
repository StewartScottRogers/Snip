namespace Snip.Fzf.Terminal.Model;

/// <summary>A rectangle of a <see cref="ScreenFrame"/>'s cells.</summary>
/// <param name="Top">The first row, from zero.</param>
/// <param name="Left">The first column, from zero.</param>
/// <param name="Height">The number of rows.</param>
/// <param name="Width">The number of columns.</param>
public readonly record struct ScreenArea(int Top, int Left, int Height, int Width);
