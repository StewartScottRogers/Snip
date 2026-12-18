using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.Parsing.Select;

/// <summary>
/// Parses the sources after <c>FROM</c> (sqlite.org <c>syntax/join-clause.html</c>): sources joined by join operators,
/// each join with an optional <c>ON expression</c> or <c>USING (names)</c>, nesting to the left. An ON or USING after
/// the first source is <c>a JOIN clause is required before ON</c> (or <c>USING</c>), raised once the clause is read
/// (observed). A NATURAL join with ON or USING parses: SQLite refuses it only after the whole statement parses
/// (observed: <c>a NATURAL join may not have an ON or USING clause</c> comes after a later syntax error), so that check
/// belongs to a later stage.
/// </summary>
internal static class SqlFromClauseParser
{
    /// <summary>Parses the sources at the cursor.</summary>
    /// <param name="expressions">The expression parser, on the shared cursor.</param>
    /// <returns>The source: one table or subquery, or the joins of several.</returns>
    /// <exception cref="SqlException">The clause is malformed: SQLite's error text.</exception>
    internal static SqlTableSource Parse(SqlExpressionParser expressions)
    {
        SqlTokenCursor cursor = expressions.Cursor;
        SqlTableSource source = SqlTableOrSubqueryParser.Parse(expressions);
        RefuseConstraintWithoutJoin(expressions);
        while (SqlJoinOperatorParser.TryParse(cursor, out SqlJoinKind kind, out bool isNatural))
        {
            SqlTableSource right = SqlTableOrSubqueryParser.Parse(expressions);
            SqlExpression? on = cursor.TryTakeKeyword("ON") ? expressions.ParseExpression() : null;
            SqlList<string> usingColumns = on is null ? ParseUsing(cursor) : [];
            source = new SqlJoinSource(source, kind, isNatural, right, on, usingColumns);
        }

        return source;
    }

    private static void RefuseConstraintWithoutJoin(SqlExpressionParser expressions)
    {
        SqlTokenCursor cursor = expressions.Cursor;
        if (cursor.TryTakeKeyword("ON"))
        {
            expressions.ParseExpression();
            throw new SqlException("a JOIN clause is required before ON");
        }

        if (ParseUsing(cursor).Count > 0)
        {
            throw new SqlException("a JOIN clause is required before USING");
        }
    }

    /// <summary><c>USING (name, ...)</c>, at least one name; empty when the cursor is not at <c>USING</c>.</summary>
    private static SqlList<string> ParseUsing(SqlTokenCursor cursor)
    {
        if (!cursor.TryTakeKeyword("USING"))
        {
            return [];
        }

        cursor.ExpectSymbol("(");
        List<string> names = [SqlTypeNameParser.TakeNameOrString(cursor)];
        while (cursor.TryTakeSymbol(","))
        {
            names.Add(SqlTypeNameParser.TakeNameOrString(cursor));
        }

        cursor.ExpectSymbol(")");
        return new SqlList<string>(names);
    }
}
