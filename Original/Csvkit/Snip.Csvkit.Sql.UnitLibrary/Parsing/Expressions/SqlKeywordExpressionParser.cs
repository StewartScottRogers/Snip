using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Parsing.Expressions;

/// <summary>
/// Parses the expressions that start with a keyword of their own: <c>CASE</c> (sqlite.org <c>lang_expr.html</c>
/// section 7), <c>CAST</c> (section 13), <c>EXISTS</c> (section 10) and <c>RAISE</c>, which only a trigger may use.
/// </summary>
internal sealed class SqlKeywordExpressionParser(SqlExpressionParser parser)
{
    private static readonly HashSet<string> NoEndingKeywords = [];

    private static readonly Dictionary<string, SqlConflictResolution> RaiseActions = new(StringComparer.Ordinal)
    {
        ["ROLLBACK"] = SqlConflictResolution.Rollback,
        ["ABORT"] = SqlConflictResolution.Abort,
        ["FAIL"] = SqlConflictResolution.Fail,
    };

    private SqlTokenCursor Cursor => parser.Cursor;

    /// <summary>Parses the keyword form at the cursor, or gives null when the current keyword starts none.</summary>
    /// <returns>The expression, or null.</returns>
    internal SqlExpression? TryParse() => Cursor.Current.Value switch
    {
        "CASE" => ParseCase(),
        "CAST" => ParseCast(),
        "EXISTS" => ParseExists(),
        "RAISE" => ParseRaise(),
        _ => null,
    };

    /// <summary>
    /// <c>CASE [operand] WHEN ... THEN ... [WHEN ...] [ELSE ...] END</c>. A CASE has an operand unless <c>WHEN</c>
    /// follows it at once, so <c>CASE END</c> reads <c>END</c> as a column and then wants a <c>WHEN</c> (observed:
    /// <c>incomplete input</c>).
    /// </summary>
    private SqlCaseExpression ParseCase()
    {
        Cursor.Advance();
        SqlExpression? operand = Cursor.IsKeyword("WHEN") ? null : parser.ParseExpression();
        List<SqlCaseBranch> branches = [];
        do
        {
            Cursor.ExpectKeyword("WHEN");
            SqlExpression when = parser.ParseExpression();
            Cursor.ExpectKeyword("THEN");
            branches.Add(new SqlCaseBranch(when, parser.ParseExpression()));
        }
        while (Cursor.IsKeyword("WHEN"));

        SqlExpression? otherwise = Cursor.TryTakeKeyword("ELSE") ? parser.ParseExpression() : null;
        Cursor.ExpectKeyword("END");
        return parser.Measure(new SqlCaseExpression(operand, new SqlList<SqlCaseBranch>(branches), otherwise));
    }

    /// <summary><c>CAST(expression AS [type-name])</c>; an empty type name is accepted (observed: <c>CAST(1 AS)</c> is 1).</summary>
    private SqlCastExpression ParseCast()
    {
        Cursor.Advance();
        Cursor.ExpectSymbol("(");
        SqlExpression operand = parser.ParseExpression();
        Cursor.ExpectKeyword("AS");
        string typeName = parser.ParseTypeName(NoEndingKeywords);
        Cursor.ExpectSymbol(")");
        return parser.Measure(new SqlCastExpression(operand, typeName));
    }

    /// <summary><c>EXISTS (select)</c>; anything but a SELECT in the parentheses is a syntax error at it (observed: <c>EXISTS (1)</c>).</summary>
    private SqlExistsExpression ParseExists()
    {
        Cursor.Advance();
        Cursor.ExpectSymbol("(");
        if (!SqlPrimaryParser.IsSelectStart(Cursor))
        {
            throw Cursor.SyntaxError();
        }

        SqlExistsExpression exists = new(parser.SelectParser.ParseSelect(Cursor));
        Cursor.ExpectSymbol(")");
        return parser.Measure(exists);
    }

    /// <summary>
    /// <c>RAISE(IGNORE)</c> or <c>RAISE(ROLLBACK|ABORT|FAIL, message)</c>. A well-formed one outside a trigger is
    /// <c>RAISE() may only be used within a trigger-program</c> (observed).
    /// </summary>
    private SqlRaiseExpression ParseRaise()
    {
        Cursor.Advance();
        Cursor.ExpectSymbol("(");
        SqlConflictResolution action = SqlConflictResolution.Ignore;
        SqlExpression? message = null;
        if (!Cursor.TryTakeKeyword("IGNORE"))
        {
            action = TakeRaiseAction();
            Cursor.ExpectSymbol(",");
            message = parser.ParseExpression();
        }

        Cursor.ExpectSymbol(")");
        return Cursor.IsInTrigger
            ? parser.Measure(new SqlRaiseExpression(action, message))
            : throw new SqlException("RAISE() may only be used within a trigger-program");
    }

    private SqlConflictResolution TakeRaiseAction()
    {
        if (!RaiseActions.TryGetValue(Cursor.Current.Value, out SqlConflictResolution action))
        {
            throw Cursor.SyntaxError();
        }

        Cursor.Advance();
        return action;
    }
}
