using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Parsing.Statements;

/// <summary>
/// <c>CREATE [UNIQUE] INDEX [IF NOT EXISTS] [schema.]index ON table (indexed-column, ...) [WHERE expr]</c> (sqlite.org
/// <c>lang_createindex.html</c>). The table's name takes no schema (observed: <c>ON main.t</c> is a syntax error at the dot).
/// </summary>
internal static class SqlCreateIndexParser
{
    /// <summary>Parses the rest of a CREATE INDEX, the cursor after <c>INDEX</c>.</summary>
    /// <param name="parser">The statement parser.</param>
    /// <param name="isUnique">True after <c>UNIQUE</c>.</param>
    /// <returns>The statement.</returns>
    internal static SqlCreateIndexStatement Parse(SqlStatementParser parser, bool isUnique)
    {
        bool ifNotExists = SqlCreateParser.TakeIfNotExists(parser);
        SqlQualifiedName index = SqlStatementTerms.TakeQualifiedName(parser.Cursor, out int nameOffset);
        parser.Cursor.ExpectKeyword("ON");
        string table = SqlStatementTerms.TakeName(parser.Cursor);
        SqlList<SqlIndexedColumn> columns = SqlStatementTerms.ParseIndexedColumns(parser);
        SqlExpression? where = SqlStatementTerms.ParseWhere(parser);
        return new SqlCreateIndexStatement(isUnique, ifNotExists, index, table, columns, where)
        {
            Definition = parser.Cursor.Slice(nameOffset, parser.Cursor.Current.Offset),
        };
    }
}
