namespace Snip.Csvkit.Sql.Storage;

/// <summary>
/// SQLite's three built-in collating functions, BINARY, NOCASE and RTRIM (<c>datatype3.html</c> section 7), found by
/// name without regard to ASCII case.
/// </summary>
public static class SqlCollations
{
    /// <summary>BINARY, the collation used when none is named (section 7.1).</summary>
    public static SqlCollation Binary { get; } = new SqlBinaryCollation();

    /// <summary>NOCASE: ASCII letters compare without regard to case.</summary>
    public static SqlCollation NoCase { get; } = new SqlNoCaseCollation();

    /// <summary>RTRIM: trailing spaces are ignored.</summary>
    public static SqlCollation Rtrim { get; } = new SqlRtrimCollation();

    /// <summary>The collation named <paramref name="name"/>, as a <c>COLLATE</c> clause names it.</summary>
    /// <param name="name">The name, in any ASCII case.</param>
    /// <returns>The collation.</returns>
    /// <exception cref="SqlException">
    /// No collation has that name: SQLite's <c>no such collation sequence: &lt;name&gt;</c>, the name as written
    /// (observed, sqlite3 3.50.4).
    /// </exception>
    public static SqlCollation Find(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return SqlAsciiCase.ToUpper(name) switch
        {
            "BINARY" => Binary,
            "NOCASE" => NoCase,
            "RTRIM" => Rtrim,
            _ => throw new SqlException($"no such collation sequence: {name}"),
        };
    }
}
