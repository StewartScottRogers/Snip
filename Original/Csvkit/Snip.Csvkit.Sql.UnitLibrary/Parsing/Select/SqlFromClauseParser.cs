using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Lexing;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.Parsing.Select;

/// <summary>
/// Parses the sources after <c>FROM</c> (sqlite.org <c>syntax/join-clause.html</c>): sources joined by join operators,
/// each join with an optional <c>ON expression</c> or <c>USING (names)</c>, nesting to the left. An ON or USING after
/// the first source is <c>a JOIN clause is required before ON</c> (or <c>USING</c>) when the next token can follow the
/// clause, else a syntax error at that token (observed). A NATURAL join with ON or USING parses: SQLite refuses it only
/// after the whole statement parses
/// (observed: <c>a NATURAL join may not have an ON or USING clause</c> comes after a later syntax error), so that check
/// belongs to a later stage.
/// </summary>
internal static class SqlFromClauseParser
{
    private const int MaximumTerms = 200;

    /// <summary>
    /// The tokens after which the sqlite3 3.50.4 shell reports <c>a JOIN clause is required before ON</c> rather than a
    /// syntax error at the token (observed over every keyword and symbol): a join operator's first word or comma, the
    /// SELECT clauses and compound operators after FROM, UPDATE's and INSERT's RETURNING, INSERT ... SELECT's upsert ON,
    /// a closing parenthesis, a semicolon, and the end of input. The shell's set differs by statement (RETURNING only
    /// after UPDATE or INSERT, ON only in INSERT ... SELECT, <c>)</c> only in parentheses); this is their union.
    /// WINDOW is left out: SQLite takes it as a keyword only before <c>name AS</c>, and this subset refuses that clause
    /// at WINDOW anyway.
    /// </summary>
    private static readonly HashSet<string> TokensThatCanFollow = new(StringComparer.OrdinalIgnoreCase)
    {
        ",", "JOIN", "CROSS", "INNER", "LEFT", "RIGHT", "FULL", "OUTER", "NATURAL",
        "WHERE", "GROUP", "HAVING", "ORDER", "LIMIT", "UNION", "INTERSECT", "EXCEPT",
        "RETURNING", "ON", ")", ";",
    };

    /// <summary>Parses the sources at the cursor.</summary>
    /// <param name="expressions">The expression parser, on the shared cursor.</param>
    /// <returns>The source: one table or subquery, or the joins of several.</returns>
    /// <exception cref="SqlException">The clause is malformed: SQLite's error text.</exception>
    internal static SqlTableSource Parse(SqlExpressionParser expressions)
    {
        SqlTokenCursor cursor = expressions.Cursor;
        SqlTableSource source = SqlTableOrSubqueryParser.Parse(expressions);
        RefuseConstraintWithoutJoin(expressions);
        int terms = 1;
        while (SqlJoinOperatorParser.TryParse(cursor, out SqlJoinKind kind, out bool isNatural))
        {
            SqlTableSource right = SqlTableOrSubqueryParser.Parse(expressions);
            SqlExpression? on = cursor.TryTakeKeyword("ON") ? expressions.ParseExpression() : null;
            SqlList<string> usingColumns = on is null ? ParseUsing(cursor) : [];
            source = new SqlJoinSource(source, kind, isNatural, right, on, usingColumns);
            cursor.Nesting.AddLevel();
            RequireFewTerms(++terms);
        }

        return source;
    }

    // Observed: 201 terms are refused once the last is read, before a table is looked for; a parenthesized join counts its own.
    private static void RequireFewTerms(int terms)
    {
        if (terms > MaximumTerms)
        {
            throw new SqlException("too many FROM clause terms, max: 200");
        }
    }

    private static void RefuseConstraintWithoutJoin(SqlExpressionParser expressions)
    {
        SqlTokenCursor cursor = expressions.Cursor;
        if (cursor.TryTakeKeyword("ON"))
        {
            expressions.ParseExpression();
            throw ConstraintWithoutJoinError(cursor, "ON");
        }

        if (ParseUsing(cursor).Count > 0)
        {
            throw ConstraintWithoutJoinError(cursor, "USING");
        }
    }

    /// <summary>
    /// <c>a JOIN clause is required before ON</c> (or <c>USING</c>) when the token at the cursor can follow the clause
    /// (<see cref="TokensThatCanFollow"/>), else SQLite's syntax error at that token, which it reports first (observed).
    /// </summary>
    private static SqlException ConstraintWithoutJoinError(SqlTokenCursor cursor, string constraint)
    {
        SqlToken next = cursor.Current;
        bool canFollow = next.Kind == SqlTokenKind.EndOfInput || TokensThatCanFollow.Contains(next.Text);
        return canFollow ? new SqlException($"a JOIN clause is required before {constraint}") : cursor.SyntaxError();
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
