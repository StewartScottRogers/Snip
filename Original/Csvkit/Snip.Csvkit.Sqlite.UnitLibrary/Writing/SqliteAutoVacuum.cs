namespace Snip.Csvkit.Sqlite.Writing;

/// <summary>A database file's <c>PRAGMA auto_vacuum</c> setting (<c>fileformat2.html</c> 1.3.12), by the pragma's numbers.</summary>
internal enum SqliteAutoVacuum
{
    /// <summary>No pointer-map pages; free pages stay in the file.</summary>
    None = 0,

    /// <summary>Pointer-map pages; SQLite gives free pages back at each commit.</summary>
    Full = 1,

    /// <summary>Pointer-map pages; SQLite gives free pages back when asked to.</summary>
    Incremental = 2,
}
