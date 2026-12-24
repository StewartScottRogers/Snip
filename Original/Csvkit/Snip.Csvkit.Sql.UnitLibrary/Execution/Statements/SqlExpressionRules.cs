using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// What SQLite allows in a DEFAULT, a CHECK and an index term, checked while it builds the schema
/// (<c>lang_createtable.html</c> 3.2 and 3.7, <c>expridx.html</c>, <c>deterministic.html</c>).
/// </summary>
internal static class SqlExpressionRules
{
    // deterministic.html section 2: the built-in scalar functions that are not deterministic.
    private static readonly string[] NonDeterministicFunctions = ["random", "randomblob", "changes", "last_insert_rowid", "total_changes"];

    private static readonly SqlLiteralKind[] ClockLiterals = [SqlLiteralKind.CurrentTime, SqlLiteralKind.CurrentDate, SqlLiteralKind.CurrentTimestamp];

    // Unquoted, unqualified TRUE and FALSE are 1 and 0 where no column takes the name (lang_expr.html 3).
    private static readonly SqlColumnExpression[] TruthWords = [new(null, null, "TRUE", false), new(null, null, "FALSE", false)];

    /// <summary>The expression and every expression inside it, not entering subqueries.</summary>
    internal static IEnumerable<SqlExpression> Nodes(SqlExpression expression) =>
        [expression, .. SqlExpressionChildren.Of(expression).SelectMany(Nodes)];

    /// <summary>Whether the expression holds a subquery, EXISTS, or IN of a subquery or table.</summary>
    internal static bool HasSubquery(SqlExpression expression) =>
        Nodes(expression).Any(node => node is SqlSubqueryExpression or SqlExistsExpression or SqlInSelectExpression or SqlInTableExpression);

    /// <summary>Whether the expression holds a parameter.</summary>
    internal static bool HasParameter(SqlExpression expression) => Nodes(expression).Any(node => node is SqlParameterExpression);

    /// <summary>
    /// <c>default value of column [name] is not constant</c> for a DEFAULT that reads a column, a subquery or a parameter
    /// (observed: <c>DEFAULT (random())</c> is allowed, <c>DEFAULT (?1)</c> is not).
    /// </summary>
    internal static void RequireConstantDefault(SqlExpression value, string column)
    {
        if (HasSubquery(value) || HasParameter(value) || Nodes(value).Any(node => node is SqlColumnExpression name && !IsTruthWord(name)))
        {
            throw new SqlException($"default value of column [{column}] is not constant");
        }
    }

    /// <summary>
    /// <c>unknown function: name()</c> for a DEFAULT calling what is not a scalar function, raised when the default is
    /// used (observed: <c>DEFAULT (count(*))</c> is created, and fails at INSERT).
    /// </summary>
    internal static void RequireScalarFunctions(SqlExpression value, SqlFunctionRegistry functions)
    {
        foreach (SqlFunctionCallExpression call in Nodes(value).OfType<SqlFunctionCallExpression>())
        {
            if (!functions.TryFindScalar(call.Name, call.Arguments.Count, call.IsStar, out _))
            {
                throw new SqlException($"unknown function: {call.Name}()");
            }
        }
    }

    /// <summary>
    /// <c>non-deterministic functions prohibited in index expressions</c>, or in <c>generated columns</c>, for an expression
    /// that calls one or reads <c>CURRENT_TIME</c> or its kin (observed). A date function is one only when it reads the clock,
    /// which is found when it is evaluated.
    /// </summary>
    /// <param name="expression">The expression.</param>
    /// <param name="place">Where it stands, as the message names it.</param>
    internal static void RequireDeterministic(SqlExpression expression, string place)
    {
        if (Nodes(expression).Any(IsNonDeterministic))
        {
            throw new SqlException($"non-deterministic functions prohibited in {place}");
        }
    }

    /// <summary>The expression inside any COLLATE, and the outermost COLLATE's name, or null.</summary>
    internal static (SqlExpression Expression, string? Collation) WithoutCollate(SqlExpression expression)
    {
        string? collation = null;
        while (expression is SqlCollateExpression collate)
        {
            collation ??= collate.Collation;
            expression = collate.Operand;
        }

        return (expression, collation);
    }

    private static bool IsNonDeterministic(SqlExpression node) => node switch
    {
        SqlFunctionCallExpression call => NonDeterministicFunctions.Contains(call.Name, SqlNameComparer.Instance),
        SqlLiteralExpression literal => ClockLiterals.Contains(literal.Kind),
        _ => false,
    };

    private static bool IsTruthWord(SqlColumnExpression name) => TruthWords.Contains(name with { Name = SqlAsciiCase.ToUpper(name.Name) });
}
