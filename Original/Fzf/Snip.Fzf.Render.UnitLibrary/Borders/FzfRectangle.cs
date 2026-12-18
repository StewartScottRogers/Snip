namespace Snip.Fzf.Render.Borders;

/// <summary>A rectangle of screen cells, as fzf 0.76.0 places a window: its top row, left column, width and height.</summary>
/// <param name="Top">The top row, from zero.</param>
/// <param name="Left">The left column, from zero.</param>
/// <param name="Width">The columns it spans; never negative.</param>
/// <param name="Height">The rows it spans; never negative.</param>
public readonly record struct FzfRectangle(int Top, int Left, int Width, int Height);
