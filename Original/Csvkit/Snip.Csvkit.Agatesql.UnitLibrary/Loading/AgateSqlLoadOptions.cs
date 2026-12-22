using System.Numerics;

namespace Snip.Csvkit.Agatesql.Loading;

/// <summary>
/// The arguments of agate-sql 0.7.3's <c>Table.to_sql</c> (<c>agatesql/table.py</c> lines 241-244) that say what to run,
/// beside those that shape the table (<see cref="Tables.AgateSqlTableOptions"/>). The defaults are <c>to_sql</c>'s.
/// </summary>
public sealed record AgateSqlLoadOptions
{
    /// <summary>Gets a value indicating whether an existing table of the same name is dropped before creating (<c>overwrite</c>, <c>--overwrite</c>); ignored unless <see cref="Create"/> is set.</summary>
    public bool Overwrite { get; init; }

    /// <summary>Gets a value indicating whether the table is created (<c>create</c>, false with <c>--no-create</c>).</summary>
    public bool Create { get; init; } = true;

    /// <summary>Gets a value indicating whether creating is skipped when the table already exists (<c>create_if_not_exists</c>, <c>--create-if-not-exists</c>).</summary>
    public bool CreateIfNotExists { get; init; }

    /// <summary>
    /// Gets a value indicating whether the rows are inserted (<c>insert</c>). csvsql passes <c>--insert</c> and
    /// <c>len(table.rows) &gt; 0</c> (csvsql.py line 218): inserting a table with no rows writes one row of defaults.
    /// </summary>
    public bool Insert { get; init; } = true;

    /// <summary>Gets the SQL written between <c>INSERT</c> and <c>INTO</c>, in order (<c>prefixes</c>, <c>--prefix</c>), such as <c>OR IGNORE</c>.</summary>
    public IReadOnlyList<string> Prefixes { get; init; } = [];

    /// <summary>Gets how many rows one execution inserts (<c>chunk_size</c>, <c>--chunk-size</c>), or <see langword="null"/> for all of them.</summary>
    public BigInteger? ChunkSize { get; init; }
}
