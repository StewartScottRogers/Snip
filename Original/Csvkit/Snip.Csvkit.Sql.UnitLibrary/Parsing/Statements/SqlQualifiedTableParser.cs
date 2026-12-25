using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.Parsing.Statements;

/// <summary>
/// The table an UPDATE or DELETE changes (sqlite.org <c>syntax/qualified-table-name.html</c>):
/// <c>[schema.]table [AS alias] [INDEXED BY index | NOT INDEXED]</c>. The alias needs its <c>AS</c> (observed:
/// <c>UPDATE t x SET</c> is a syntax error at <c>x</c>). As in the SELECT parser, <c>NOT INDEXED</c> is dropped (it
/// only steers the query planner) and <c>INDEXED BY</c> is outside the subset: SQLite answers it with
/// <c>no such index</c> or by planning around that index, so it is refused as a syntax error at <c>INDEXED</c>. A
/// trigger may have neither, nor an alias (observed).
/// </summary>
internal static class SqlQualifiedTableParser
{
    /// <summary>Parses the qualified table name at the cursor.</summary>
    /// <param name="cursor">The cursor.</param>
    /// <returns>The table and its alias, or null.</returns>
    internal static (SqlQualifiedName Table, string? Alias) Parse(SqlTokenCursor cursor)
    {
        SqlQualifiedName table = SqlStatementTerms.TakeWrittenTable(cursor);
        if (cursor.IsInTrigger)
        {
            RequireNotIndexed(cursor);
            return (table, null);
        }

        string? alias = SqlStatementTerms.TakeAlias(cursor);
        if (cursor.IsKeyword("INDEXED"))
        {
            throw cursor.SyntaxError();
        }

        if (cursor.TryTakeKeyword("NOT"))
        {
            cursor.ExpectKeyword("INDEXED");
        }

        return (table, alias);
    }

    private static void RequireNotIndexed(SqlTokenCursor cursor)
    {
        string? clause = cursor.IsKeyword("INDEXED") ? "INDEXED BY" : cursor.IsKeyword("NOT") ? "NOT INDEXED" : null;
        if (clause is not null)
        {
            throw new SqlException($"the {clause} clause is not allowed on UPDATE or DELETE statements within triggers");
        }
    }
}
