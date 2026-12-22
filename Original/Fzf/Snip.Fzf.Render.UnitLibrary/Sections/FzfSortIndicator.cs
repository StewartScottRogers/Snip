namespace Snip.Fzf.Render.Sections;

/// <summary>What the info line says about sorting; fzf shows it only when a key is bound to <c>toggle-sort</c>.</summary>
public enum FzfSortIndicator
{
    /// <summary>Nothing: no key toggles sorting.</summary>
    None,

    /// <summary><c>+S</c>: results are sorted.</summary>
    Sorted,

    /// <summary><c>-S</c>: results are in input order.</summary>
    Unsorted,
}
