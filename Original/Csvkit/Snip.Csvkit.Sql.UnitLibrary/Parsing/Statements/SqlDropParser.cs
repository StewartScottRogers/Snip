using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Lexing;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.Parsing.Statements;

/// <summary>
/// <c>DROP TABLE|INDEX|VIEW|TRIGGER [IF EXISTS] [schema.]name</c> (sqlite.org <c>lang_droptable.html</c>,
/// <c>lang_dropindex.html</c>, <c>lang_dropview.html</c>, <c>lang_droptrigger.html</c>).
/// </summary>
internal static class SqlDropParser
{
    private static readonly Dictionary<string, SqlDropObjectKind> Kinds = new(StringComparer.Ordinal)
    {
        ["TABLE"] = SqlDropObjectKind.Table,
        ["INDEX"] = SqlDropObjectKind.Index,
        ["VIEW"] = SqlDropObjectKind.View,
        ["TRIGGER"] = SqlDropObjectKind.Trigger,
    };

    /// <summary>Parses the DROP statement at the cursor's <c>DROP</c>.</summary>
    /// <param name="parser">The statement parser.</param>
    /// <returns>The statement.</returns>
    internal static SqlStatement Parse(SqlStatementParser parser)
    {
        SqlTokenCursor cursor = parser.Cursor;
        cursor.ExpectKeyword("DROP");
        SqlToken token = cursor.Current;
        if (token.Kind != SqlTokenKind.Keyword || !Kinds.TryGetValue(token.Value, out SqlDropObjectKind kind))
        {
            throw cursor.SyntaxError();
        }

        cursor.Advance();
        bool ifExists = cursor.TryTakeKeyword("IF");
        if (ifExists)
        {
            cursor.ExpectKeyword("EXISTS");
        }

        return new SqlDropStatement(kind, ifExists, SqlStatementTerms.TakeQualifiedName(cursor));
    }
}
