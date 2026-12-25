using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Lexing;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.Parsing.Statements;

/// <summary>
/// The small pieces several statements share: names (which may be written as 'strings' wherever SQLite takes the name
/// of a table, column, index, constraint or savepoint; observed: <c>CREATE TABLE 'x'('a')</c>), qualified names,
/// conflict algorithms, parenthesized name lists, sort lists and <c>(expression)</c>.
/// </summary>
internal static class SqlStatementTerms
{
    private static readonly Dictionary<string, SqlConflictResolution> ConflictResolutions = new(StringComparer.Ordinal)
    {
        ["ROLLBACK"] = SqlConflictResolution.Rollback,
        ["ABORT"] = SqlConflictResolution.Abort,
        ["FAIL"] = SqlConflictResolution.Fail,
        ["IGNORE"] = SqlConflictResolution.Ignore,
        ["REPLACE"] = SqlConflictResolution.Replace,
    };

    /// <summary>True when the current token can stand as a name here: a name, or a 'string'.</summary>
    /// <param name="cursor">The cursor.</param>
    /// <returns>Whether it can.</returns>
    internal static bool IsNameOrString(SqlTokenCursor cursor) => cursor.IsName || cursor.Current.Kind == SqlTokenKind.String;

    /// <summary>Takes a name or a 'string' standing as one.</summary>
    /// <param name="cursor">The cursor.</param>
    /// <returns>The name, without quotes.</returns>
    internal static string TakeName(SqlTokenCursor cursor) => SqlTypeNameParser.TakeNameOrString(cursor);

    /// <summary>Takes <c>name</c> or <c>schema.name</c>; a third part is a syntax error at its dot (observed).</summary>
    /// <param name="cursor">The cursor.</param>
    /// <returns>The name.</returns>
    internal static SqlQualifiedName TakeQualifiedName(SqlTokenCursor cursor) => TakeQualifiedName(cursor, out _);

    /// <summary>Takes a name as <see cref="TakeQualifiedName(SqlTokenCursor)"/> does, and says where its last part starts.</summary>
    /// <param name="cursor">The cursor.</param>
    /// <param name="nameOffset">The index of the name's first character, after any schema and dot.</param>
    /// <returns>The name.</returns>
    internal static SqlQualifiedName TakeQualifiedName(SqlTokenCursor cursor, out int nameOffset)
    {
        nameOffset = cursor.Current.Offset;
        string first = TakeName(cursor);
        if (!cursor.TryTakeSymbol("."))
        {
            return new SqlQualifiedName(null, first);
        }

        nameOffset = cursor.Current.Offset;
        return new SqlQualifiedName(first, TakeName(cursor));
    }

    /// <summary>Takes the name of the table an INSERT, UPDATE or DELETE writes to, which in a trigger has no schema.</summary>
    /// <param name="cursor">The cursor.</param>
    /// <returns>The name.</returns>
    internal static SqlQualifiedName TakeWrittenTable(SqlTokenCursor cursor)
    {
        SqlQualifiedName table = TakeQualifiedName(cursor);
        return cursor.IsInTrigger && table.Schema is not null
            ? throw new SqlException("qualified table names are not allowed on INSERT, UPDATE, and DELETE statements within triggers")
            : table;
    }

    /// <summary>Takes an optional <c>AS name</c>.</summary>
    /// <param name="cursor">The cursor.</param>
    /// <returns>The alias, or null.</returns>
    internal static string? TakeAlias(SqlTokenCursor cursor) => cursor.TryTakeKeyword("AS") ? TakeName(cursor) : null;

    /// <summary>Takes one of <c>ROLLBACK ABORT FAIL IGNORE REPLACE</c>, as after <c>OR</c> or <c>ON CONFLICT</c>.</summary>
    /// <param name="cursor">The cursor.</param>
    /// <returns>The algorithm.</returns>
    /// <exception cref="SqlException">Another token: SQLite's syntax error at it.</exception>
    internal static SqlConflictResolution TakeConflictResolution(SqlTokenCursor cursor)
    {
        SqlToken token = cursor.Current;
        if (token.Kind != SqlTokenKind.Keyword || !ConflictResolutions.TryGetValue(token.Value, out SqlConflictResolution resolution))
        {
            throw cursor.SyntaxError();
        }

        cursor.Advance();
        return resolution;
    }

    /// <summary>Takes an optional <c>ON CONFLICT algorithm</c> of a constraint (sqlite.org <c>lang_conflict.html</c>).</summary>
    /// <param name="cursor">The cursor.</param>
    /// <returns>The algorithm, or null when there is none.</returns>
    internal static SqlConflictResolution? TakeOnConflict(SqlTokenCursor cursor)
    {
        if (!cursor.TryTakeKeyword("ON"))
        {
            return null;
        }

        cursor.ExpectKeyword("CONFLICT");
        return TakeConflictResolution(cursor);
    }

    /// <summary>Takes <c>(name, ...)</c>: one or more names in parentheses, as an INSERT's column list.</summary>
    /// <param name="cursor">The cursor.</param>
    /// <returns>The names.</returns>
    internal static SqlList<string> TakeNameList(SqlTokenCursor cursor)
    {
        cursor.ExpectSymbol("(");
        List<string> names = [TakeName(cursor)];
        while (cursor.TryTakeSymbol(","))
        {
            names.Add(TakeName(cursor));
        }

        cursor.ExpectSymbol(")");
        return new SqlList<string>(names);
    }

    /// <summary>
    /// Parses a CHECK's <c>(condition)</c> as <see cref="ParseParenthesized"/> does, and keeps the condition as written
    /// from its first token to its last, which SQLite's <c>CHECK constraint failed</c> names an unnamed CHECK by
    /// (observed: <c>CHECK ( c  &lt;  10 )</c> fails as <c>c  &lt;  10</c>).
    /// </summary>
    /// <param name="parser">The statement parser.</param>
    /// <returns>The condition and its text.</returns>
    internal static (SqlExpression Condition, string Text) ParseCheckCondition(SqlStatementParser parser)
    {
        parser.Cursor.ExpectSymbol("(");
        int start = parser.Cursor.Current.Offset;
        SqlExpression condition = parser.Expressions.ParseExpression();
        string text = parser.Cursor.Slice(start, parser.Cursor.PreviousEnd);
        parser.Cursor.ExpectSymbol(")");
        return (condition, text);
    }

    /// <summary>
    /// Parses <c>(expression)</c>, as after <c>CHECK</c> or a generated column's <c>AS</c>. The parentheses are the
    /// clause's own, so <c>CHECK (SELECT 1)</c> is a syntax error at <c>SELECT</c> (observed), while
    /// <c>CHECK ((SELECT 1))</c> parses.
    /// </summary>
    /// <param name="parser">The statement parser.</param>
    /// <returns>The expression.</returns>
    internal static SqlExpression ParseParenthesized(SqlStatementParser parser)
    {
        parser.Cursor.ExpectSymbol("(");
        SqlExpression expression = parser.Expressions.ParseExpression();
        parser.Cursor.ExpectSymbol(")");
        return expression;
    }

    /// <summary>
    /// Parses the SELECT at the cursor (<c>SELECT</c>, <c>VALUES</c> or <c>WITH</c>) through
    /// <see cref="SqlStatementParser.Clauses"/>; any other token is SQLite's syntax error at it.
    /// </summary>
    /// <param name="parser">The statement parser.</param>
    /// <returns>The SELECT.</returns>
    internal static SqlSelectStatement ParseSelect(SqlStatementParser parser)
    {
        SqlTokenCursor cursor = parser.Cursor;
        if (!cursor.IsKeyword("SELECT") && !cursor.IsKeyword("VALUES") && !cursor.IsKeyword("WITH"))
        {
            throw cursor.SyntaxError();
        }

        return parser.Clauses.ParseSelect(cursor);
    }

    /// <summary>Parses an optional <c>WHERE expression</c>.</summary>
    /// <param name="parser">The statement parser.</param>
    /// <returns>The condition, or null.</returns>
    internal static SqlExpression? ParseWhere(SqlStatementParser parser) =>
        parser.Cursor.TryTakeKeyword("WHERE") ? parser.Expressions.ParseExpression() : null;

    /// <summary>
    /// Parses <c>(indexed-column, ...)</c> of an index, a PRIMARY KEY or UNIQUE table constraint, or an upsert target:
    /// each an expression and an optional <c>ASC</c> or <c>DESC</c>. <c>NULLS FIRST</c> and <c>NULLS LAST</c> parse but
    /// are refused there with <c>unsupported use of NULLS FIRST</c> (or <c>LAST</c>) (observed).
    /// </summary>
    /// <param name="parser">The statement parser.</param>
    /// <returns>The columns, one or more.</returns>
    internal static SqlList<SqlIndexedColumn> ParseIndexedColumns(SqlStatementParser parser)
    {
        parser.Cursor.ExpectSymbol("(");
        List<SqlIndexedColumn> columns = [ParseIndexedColumn(parser)];
        while (parser.Cursor.TryTakeSymbol(","))
        {
            columns.Add(ParseIndexedColumn(parser));
        }

        parser.Cursor.ExpectSymbol(")");
        return new SqlList<SqlIndexedColumn>(columns);
    }

    /// <summary>Parses one indexed column of <see cref="ParseIndexedColumns"/>, the cursor already inside the parentheses.</summary>
    /// <param name="parser">The statement parser.</param>
    /// <returns>The column.</returns>
    internal static SqlIndexedColumn ParseIndexedColumn(SqlStatementParser parser)
    {
        SqlOrderingTerm term = parser.Expressions.ParseOrderingTerm();
        if (term.Nulls != SqlNullsOrder.Default)
        {
            throw new SqlException($"unsupported use of NULLS {(term.Nulls == SqlNullsOrder.First ? "FIRST" : "LAST")}");
        }

        return new SqlIndexedColumn(term.Expression, term.Direction);
    }
}
