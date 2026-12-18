using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Parsing.Statements;

/// <summary>
/// The assignments after <c>SET</c> in an UPDATE or an upsert's <c>DO UPDATE</c> (sqlite.org <c>lang_update.html</c>):
/// one or more of <c>column = expr</c> or <c>(column, ...) = expr</c>, separated by commas. A column is a bare name,
/// never <c>table.column</c> (observed: a syntax error at the dot). Whether a column list and its row value have the same
/// size is checked when the statement runs (<c>2 columns assigned 1 values</c>).
/// </summary>
internal static class SqlAssignmentListParser
{
    /// <summary>Parses the assignments at the cursor, just after <c>SET</c>.</summary>
    /// <param name="parser">The statement parser.</param>
    /// <returns>The assignments, one or more.</returns>
    internal static SqlList<SqlAssignment> Parse(SqlStatementParser parser)
    {
        List<SqlAssignment> assignments = [ParseAssignment(parser)];
        while (parser.Cursor.TryTakeSymbol(","))
        {
            assignments.Add(ParseAssignment(parser));
        }

        return new SqlList<SqlAssignment>(assignments);
    }

    private static SqlAssignment ParseAssignment(SqlStatementParser parser)
    {
        SqlList<string> columns = parser.Cursor.IsSymbol("(")
            ? SqlStatementTerms.TakeNameList(parser.Cursor)
            : [SqlStatementTerms.TakeName(parser.Cursor)];
        parser.Cursor.ExpectSymbol("=");
        return new SqlAssignment(columns, parser.Expressions.ParseExpression());
    }
}
