namespace Snip.Csvkit.Sqlite.Writing;

/// <summary>A page's kind as its pointer-map entry names it (<c>fileformat2.html</c> 1.8). No free page is ever written.</summary>
internal enum SqlitePageKind : byte
{
    /// <summary>A b-tree's root page.</summary>
    Root = 1,

    /// <summary>The first page of an overflow chain; its parent is the b-tree page with the cell.</summary>
    FirstOverflow = 3,

    /// <summary>A later page of an overflow chain; its parent is the page before it.</summary>
    LaterOverflow = 4,

    /// <summary>A b-tree page that is not a root.</summary>
    Child = 5,
}
