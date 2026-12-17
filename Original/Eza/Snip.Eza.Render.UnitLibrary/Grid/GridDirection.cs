namespace Snip.Eza.Render.Grid;

/// <summary>The order eza fills a grid in.</summary>
public enum GridDirection
{
    /// <summary><c>-G</c>/<c>--grid</c> (the default): down each column, then across.</summary>
    Down,

    /// <summary><c>-x</c>/<c>--across</c>: across each row, then down.</summary>
    Across,
}
