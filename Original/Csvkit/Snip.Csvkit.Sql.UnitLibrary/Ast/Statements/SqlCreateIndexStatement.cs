namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary><c>CREATE [UNIQUE] INDEX [IF NOT EXISTS] name ON table (columns) [WHERE condition]</c> (sqlite.org <c>lang_createindex.html</c>).</summary>
/// <param name="IsUnique">True for <c>UNIQUE</c>.</param>
/// <param name="IfNotExists">True for <c>IF NOT EXISTS</c>.</param>
/// <param name="Index">The index's name.</param>
/// <param name="Table">The indexed table's name, without quotes (it is always in the index's schema).</param>
/// <param name="Columns">The indexed columns.</param>
/// <param name="Where">The partial index's condition, or null.</param>
public sealed record SqlCreateIndexStatement(bool IsUnique, bool IfNotExists, SqlQualifiedName Index, string Table, SqlList<SqlIndexedColumn> Columns, SqlExpression? Where) : SqlStatement
{
    /// <summary>
    /// The text SQLite keeps in <c>sqlite_schema</c> after <c>CREATE [UNIQUE] INDEX </c>, from the index's name without its
    /// schema to the token after the statement, comments and white space before it included (observed); null for a tree
    /// built without text, which cannot be run.
    /// </summary>
    public string? Definition { get; init; }
}
