namespace Snip.Eza.Render.Rendering;

/// <summary>The view eza 0.23.5 lists entries in.</summary>
public enum EntryLayout
{
    /// <summary><c>-1</c>/<c>--oneline</c>: one name per line.</summary>
    OneLine,

    /// <summary>The default grid (<c>-G</c>/<c>--grid</c>, or <c>-x</c>/<c>--across</c>), one line per name when no width is known.</summary>
    Grid,

    /// <summary><c>-l</c>/<c>--long</c>: the long table, or grid-details with <c>-G</c> and a known width.</summary>
    Long,
}
