namespace Snip.Fzf.Render.Borders;

/// <summary>A number of lines or columns on each side of a rectangle, in fzf's order: top, right, bottom, left.</summary>
/// <param name="Top">The lines above.</param>
/// <param name="Right">The columns on the right.</param>
/// <param name="Bottom">The lines below.</param>
/// <param name="Left">The columns on the left.</param>
public readonly record struct FzfEdges(int Top, int Right, int Bottom, int Left);
