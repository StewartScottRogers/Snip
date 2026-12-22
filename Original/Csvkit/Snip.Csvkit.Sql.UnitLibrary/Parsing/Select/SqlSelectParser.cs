using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Lexing;
using Snip.Csvkit.Sql.Parsing.Expressions;
using Snip.Csvkit.Sql.Parsing.Statements;

namespace Snip.Csvkit.Sql.Parsing.Select;

/// <summary>
/// Parses a SELECT statement (sqlite.org <c>lang_select.html</c>, <c>lang_with.html</c>): an optional <c>WITH</c>
/// clause, select cores and <c>VALUES</c> lists joined by <c>UNION [ALL]</c>, <c>INTERSECT</c> and <c>EXCEPT</c> (left
/// to right, one precedence), then <c>ORDER BY</c> and <c>LIMIT a [OFFSET b | , b]</c> for the whole. It is the
/// expression parser's <see cref="ISqlSelectParser"/>, so subqueries in expressions parse through it, and the statement
/// parser's <see cref="ISqlSelectClauseParser"/>, so INSERT, UPDATE and DELETE read their WITH and FROM clauses here.
/// </summary>
/// <remarks>
/// Observed from the sqlite3 3.50.4 shell, where the pages are silent: each SELECT core may carry an ORDER BY and LIMIT,
/// but one before a compound operator is <c>ORDER BY clause should come after UNION not before</c> (or <c>LIMIT</c>, and
/// <c>UNION ALL</c>, <c>INTERSECT</c> or <c>EXCEPT</c>), raised once the next part is read; a VALUES list takes neither,
/// so <c>VALUES (1) LIMIT 1</c> is <c>near "LIMIT": syntax error</c>; more than 500 parts are
/// <c>too many terms in compound SELECT</c>, raised once the whole statement is read.
/// </remarks>
public sealed class SqlSelectParser : ISqlSelectClauseParser
{
    private const int MaximumCompoundTerms = 500;

    private static readonly Dictionary<string, SqlCompoundOperator> CompoundOperators = new(StringComparer.Ordinal)
    {
        ["UNION"] = SqlCompoundOperator.Union,
        ["INTERSECT"] = SqlCompoundOperator.Intersect,
        ["EXCEPT"] = SqlCompoundOperator.Except,
    };

    private static readonly Dictionary<SqlCompoundOperator, string> CompoundOperatorNames = new()
    {
        [SqlCompoundOperator.Union] = "UNION",
        [SqlCompoundOperator.UnionAll] = "UNION ALL",
        [SqlCompoundOperator.Intersect] = "INTERSECT",
        [SqlCompoundOperator.Except] = "EXCEPT",
    };

    /// <summary>Parses the whole of <paramref name="sql"/> as one SELECT.</summary>
    /// <param name="sql">The SELECT's text, without a closing semicolon.</param>
    /// <returns>The SELECT's tree.</returns>
    /// <exception cref="SqlException">The text is not one SELECT: SQLite's error at the first token that does not fit.</exception>
    public static SqlSelectStatement Parse(string sql)
    {
        return SqlDeepStack.Run(() => ParseWhole(new SqlTokenCursor(sql)));
    }

    /// <inheritdoc/>
    public SqlSelectStatement ParseSelect(SqlTokenCursor cursor)
    {
        ArgumentNullException.ThrowIfNull(cursor);
        cursor.Nesting.OpenSelect();
        SqlExpressionParser expressions = new(cursor, this);
        SqlList<SqlCommonTableExpression> with = SqlWithClauseParser.Parse(expressions);
        SqlSelectBody body = ParseTerm(expressions);
        int terms = 1;
        Tail tail = ParseTail(expressions, body);
        while (TryTakeCompoundOperator(cursor, out SqlCompoundOperator compound))
        {
            SqlSelectBody right = ParseTerm(expressions);
            RefuseTailBefore(tail, compound);
            body = new SqlCompoundSelect(body, compound, right);
            cursor.Nesting.AddLevel();
            terms++;
            tail = ParseTail(expressions, right);
        }

        if (terms > MaximumCompoundTerms)
        {
            throw new SqlException("too many terms in compound SELECT");
        }

        return cursor.Nesting.CloseSelect(new SqlSelectStatement(with, body, tail.OrderBy, tail.Limit, tail.Offset));
    }

    private static SqlSelectStatement ParseWhole(SqlTokenCursor cursor)
    {
        SqlSelectStatement select = new SqlSelectParser().ParseSelect(cursor);
        if (cursor.Current.Kind != SqlTokenKind.EndOfInput)
        {
            throw cursor.SyntaxError();
        }

        return select;
    }

    private static SqlSelectBody ParseTerm(SqlExpressionParser expressions) =>
        expressions.Cursor.IsKeyword("VALUES") ? SqlValuesParser.Parse(expressions) : SqlSelectCoreParser.Parse(expressions);

    private static bool TryTakeCompoundOperator(SqlTokenCursor cursor, out SqlCompoundOperator compound)
    {
        SqlToken token = cursor.Current;
        if (token.Kind != SqlTokenKind.Keyword || !CompoundOperators.TryGetValue(token.Value, out compound))
        {
            compound = default;
            return false;
        }

        cursor.Advance();
        if (compound == SqlCompoundOperator.Union && cursor.TryTakeKeyword("ALL"))
        {
            compound = SqlCompoundOperator.UnionAll;
        }

        return true;
    }

    private static void RefuseTailBefore(Tail tail, SqlCompoundOperator compound)
    {
        if (tail.OrderBy.Count > 0)
        {
            throw new SqlException($"ORDER BY clause should come after {CompoundOperatorNames[compound]} not before");
        }

        if (tail.Limit is not null)
        {
            throw new SqlException($"LIMIT clause should come after {CompoundOperatorNames[compound]} not before");
        }
    }

    /// <inheritdoc/>
    /// <remarks>Reads the clause as a SELECT's own, so <c>WITH RECURSIVE</c> is refused the same way in every statement.</remarks>
    public SqlList<SqlCommonTableExpression> ParseWith(SqlTokenCursor cursor)
    {
        ArgumentNullException.ThrowIfNull(cursor);
        return SqlWithClauseParser.Parse(new SqlExpressionParser(cursor, this));
    }

    /// <inheritdoc/>
    /// <remarks>Reads the clause as a SELECT's own, so <c>INDEXED BY</c> is refused the same way in every statement.</remarks>
    public SqlTableSource ParseFrom(SqlTokenCursor cursor)
    {
        ArgumentNullException.ThrowIfNull(cursor);
        return SqlFromClauseParser.Parse(new SqlExpressionParser(cursor, this));
    }

    /// <summary>The ORDER BY and LIMIT after a select core; none after a VALUES list.</summary>
    private static Tail ParseTail(SqlExpressionParser expressions, SqlSelectBody term)
    {
        if (term is SqlValuesBody)
        {
            return new Tail([], null, null);
        }

        SqlList<SqlOrderingTerm> orderBy = ParseOrderBy(expressions);
        if (!expressions.Cursor.TryTakeKeyword("LIMIT"))
        {
            return new Tail(orderBy, null, null);
        }

        SqlExpression first = expressions.ParseExpression();
        if (expressions.Cursor.TryTakeKeyword("OFFSET"))
        {
            return new Tail(orderBy, first, expressions.ParseExpression());
        }

        return expressions.Cursor.TryTakeSymbol(",")
            ? new Tail(orderBy, expressions.ParseExpression(), first)
            : new Tail(orderBy, first, null);
    }

    private static SqlList<SqlOrderingTerm> ParseOrderBy(SqlExpressionParser expressions)
    {
        SqlTokenCursor cursor = expressions.Cursor;
        if (!cursor.TryTakeKeyword("ORDER"))
        {
            return [];
        }

        cursor.ExpectKeyword("BY");
        List<SqlOrderingTerm> terms = [expressions.ParseOrderingTerm()];
        while (cursor.TryTakeSymbol(","))
        {
            terms.Add(expressions.ParseOrderingTerm());
        }

        return new SqlList<SqlOrderingTerm>(terms);
    }

    /// <summary>A select core's ORDER BY and LIMIT.</summary>
    private sealed record Tail(SqlList<SqlOrderingTerm> OrderBy, SqlExpression? Limit, SqlExpression? Offset);
}
