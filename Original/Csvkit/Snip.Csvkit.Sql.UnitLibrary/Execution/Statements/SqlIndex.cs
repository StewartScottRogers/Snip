namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>An index CREATE INDEX made, or the one SQLite makes for a UNIQUE or PRIMARY KEY constraint.</summary>
/// <param name="Name">The index's name as created, or <c>sqlite_autoindex_table_N</c> for a constraint's.</param>
/// <param name="Table">The table it indexes.</param>
/// <param name="Sql">Its CREATE INDEX text as <c>sqlite_schema</c> keeps it, or null for a constraint's.</param>
/// <param name="Keys">The keys it gives the table's rows.</param>
/// <param name="Unique">What holds the table's rows to it when it is UNIQUE, else null.</param>
internal sealed record SqlIndex(string Name, SqlTable Table, string? Sql, SqlIndexKeys Keys, SqlUniqueIndex? Unique)
{
    /// <summary>Whether it is the PRIMARY KEY of a WITHOUT ROWID table: the table itself, which <c>sqlite_schema</c> lists as no index.</summary>
    internal bool IsItsTable => Table.PrimaryKey?.Index == this;
}
