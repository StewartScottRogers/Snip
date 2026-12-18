using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.Parsing.Statements;

/// <summary>
/// The table an UPDATE or DELETE changes (sqlite.org <c>syntax/qualified-table-name.html</c>):
/// <c>[schema.]table [AS alias] [INDEXED BY index | NOT INDEXED]</c>. The alias needs its <c>AS</c> (observed:
/// <c>UPDATE t x SET</c> is a syntax error at <c>x</c>). The index hint parses and is not kept: it only steers the
/// query planner, and an in-memory table scan answers the same rows.
/// </summary>
internal static class SqlQualifiedTableParser
{
    /// <summary>Parses the qualified table name at the cursor.</summary>
    /// <param name="cursor">The cursor.</param>
    /// <returns>The table and its alias, or null.</returns>
    internal static (SqlQualifiedName Table, string? Alias) Parse(SqlTokenCursor cursor)
    {
        SqlQualifiedName table = SqlStatementTerms.TakeQualifiedName(cursor);
        string? alias = SqlStatementTerms.TakeAlias(cursor);
        if (cursor.TryTakeKeyword("INDEXED"))
        {
            cursor.ExpectKeyword("BY");
            SqlStatementTerms.TakeName(cursor);
        }
        else if (cursor.TryTakeKeyword("NOT"))
        {
            cursor.ExpectKeyword("INDEXED");
        }

        return (table, alias);
    }
}
