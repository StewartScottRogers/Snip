using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.Parsing.Statements;

/// <summary>
/// <c>CREATE [TEMP] VIEW [IF NOT EXISTS] [schema.]name [(column, ...)] AS select</c> (sqlite.org <c>lang_createview.html</c>).
/// A parameter anywhere in the SELECT is <c>parameters are not allowed in views</c>, and a COLLATE or a direction after a
/// column's name is <c>syntax error after column name "name"</c> (observed).
/// </summary>
internal static class SqlCreateViewParser
{
    /// <summary>Parses the rest of a CREATE VIEW, the cursor after <c>VIEW</c>.</summary>
    /// <param name="parser">The statement parser.</param>
    /// <param name="isTemporary">True after <c>TEMP</c> or <c>TEMPORARY</c>.</param>
    /// <returns>The statement.</returns>
    internal static SqlCreateViewStatement Parse(SqlStatementParser parser, bool isTemporary)
    {
        SqlTokenCursor cursor = parser.Cursor;
        bool ifNotExists = SqlCreateParser.TakeIfNotExists(parser);
        SqlQualifiedName view = SqlStatementTerms.TakeQualifiedName(cursor, out int nameOffset);
        SqlList<string> columns = cursor.IsSymbol("(") ? SqlForeignKeyClauseParser.TakeColumnNames(cursor) : [];
        cursor.ExpectKeyword("AS");
        SqlSelectStatement select = SqlStatementTerms.ParseSelect(parser);
        string definition = cursor.Slice(nameOffset, cursor.Current.Offset).TrimEnd(' ', '\t', '\n', '\f', '\r');
        return new SqlCreateViewStatement(isTemporary, ifNotExists, view, columns, select, definition, SqlSelectReferenceCollector.Of(select, cursor.Nesting));
    }
}
