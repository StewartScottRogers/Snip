using Snip.Csvkit.Sql;
using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Parsing.Select;
using Snip.Csvkit.Sql.Parsing.Statements;

namespace Snip.Csvkit.Sqlite.Reading;

/// <summary>
/// Checks that a schema row's text is the CREATE statement the row says it is before a session runs it: the file is
/// untrusted, and the text could be any SQL. SQLite stores it without TEMP, IF NOT EXISTS, AS SELECT or a schema name
/// (<c>fileformat2.html</c> 2.6).
/// </summary>
internal static class SqliteCreateStatement
{
    /// <summary>SQLite's default limit on a table's columns (<c>limits.html</c> 2).</summary>
    internal const int MostColumns = 2000;

    /// <summary>The CREATE TABLE, CREATE INDEX or CREATE VIEW text of a schema row.</summary>
    /// <exception cref="SqlException">The text is missing, malformed, or another statement than the row's.</exception>
    internal static string TextOf(SqliteSchemaEntry entry)
    {
        string text = entry.Sql ?? throw NotItsCreateStatement();
        if (entry.Type != "view")
        {
            SqlNesting.RequireShallow(text);
        }

        SqlList<SqlStatement> statements = SqlStatementParser.Parse(text, new SqlSelectParser());
        return statements.Count == 1 && IsCreateOf(entry, statements[0]) ? text : throw NotItsCreateStatement();
    }

    private static bool IsCreateOf(SqliteSchemaEntry entry, SqlStatement statement) => statement switch
    {
        SqlCreateTableStatement table => IsPlainTable(entry, table),
        SqlCreateIndexStatement index => IsPlainIndex(entry, index),
        SqlCreateViewStatement view => IsPlainView(entry, view),
        _ => false,
    };

    private static bool IsPlainTable(SqliteSchemaEntry entry, SqlCreateTableStatement table) =>
        IsUndecorated(table)
        && entry.Type == "table"
        && Names(table.Table, entry.Name)
        && HasAllowedColumnCount(table);

    private static bool IsUndecorated(SqlCreateTableStatement table) => !table.IsTemporary && !table.IfNotExists && table.AsSelect is null;

    private static bool IsPlainIndex(SqliteSchemaEntry entry, SqlCreateIndexStatement index) =>
        !index.IfNotExists
        && entry.Type == "index"
        && Names(index.Index, entry.Name)
        && string.Equals(index.Table, entry.TableName, StringComparison.OrdinalIgnoreCase);

    // The session keeps a view's text as SQLite would store it, so text of any other form could not be saved as it was.
    private static bool IsPlainView(SqliteSchemaEntry entry, SqlCreateViewStatement view) =>
        entry.Type == "view"
        && entry.Sql == "CREATE VIEW " + view.Definition
        && view.View == new SqlQualifiedName(null, entry.Name)
        && entry.TableName == entry.Name;

    private static bool HasAllowedColumnCount(SqlCreateTableStatement table) =>
        table.Columns.Count <= MostColumns ? true : throw new SqlException($"too many columns on {table.Table.Name}");

    private static bool Names(SqlQualifiedName written, string name) =>
        written.Schema is null && string.Equals(written.Name, name, StringComparison.OrdinalIgnoreCase);

    private static SqlException NotItsCreateStatement() => new("its sqlite_schema row does not hold its CREATE statement");
}
