using System.Diagnostics.CodeAnalysis;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>
/// What an expression needs from the statement running it: the current row's columns, the bound parameters, the rows of
/// a subquery, an aggregate's value for the current group and the statement's time. The SELECT executor implements it;
/// <see cref="SqlExpressionEvaluator"/> only asks, so evaluation has no dependency on execution.
/// </summary>
public interface ISqlEvaluationScope
{
    /// <summary>
    /// The time the statement started, which <c>CURRENT_TIME</c>, <c>CURRENT_DATE</c> and <c>CURRENT_TIMESTAMP</c> show
    /// in UTC: one value for the whole statement.
    /// </summary>
    DateTimeOffset StatementTime { get; }

    /// <summary>
    /// What the expression is in, such as <c>a generated column</c>, when it must have the same value every time, so that a date
    /// function there may not read the clock or the time zone (<c>deterministic.html</c> section 3); else <see langword="null"/>.
    /// </summary>
    string? DeterministicPlace => null;

    /// <summary>Finds a column reference in the current row.</summary>
    /// <param name="column">The reference.</param>
    /// <param name="binding">The column's value, affinity and collation, or <see langword="null"/>.</param>
    /// <returns>
    /// False when no column has that name; the evaluator then reads <c>TRUE</c>, <c>FALSE</c> and a "double-quoted" name
    /// as literals, or raises <c>no such column</c>.
    /// </returns>
    bool TryResolveColumn(SqlColumnExpression column, [NotNullWhen(true)] out SqlColumnBinding? binding);

    /// <summary>The value bound to a parameter; NULL when none is bound (<c>lang_expr.html</c> section 4).</summary>
    /// <param name="parameter">The parameter.</param>
    /// <returns>The value.</returns>
    SqlValue BindParameter(SqlParameterExpression parameter);

    /// <summary>Runs a subquery (a scalar subquery, <c>EXISTS</c> or the right of <c>IN</c>), correlated with the current row.</summary>
    /// <param name="select">The subquery.</param>
    /// <returns>Its columns and all its rows.</returns>
    SqlSubqueryResult RunSubquery(SqlSelectStatement select);

    /// <summary>
    /// Reads the right of <c>x IN table</c> or <c>x IN function(arguments)</c>, which <c>lang_expr.html</c> section 8 reads
    /// as <c>(SELECT * FROM name)</c>.
    /// </summary>
    /// <param name="expression">The IN expression whose right side is read.</param>
    /// <returns>The table's columns and rows.</returns>
    SqlSubqueryResult ReadTable(SqlInTableExpression expression);

    /// <summary>An aggregate function call's value for the current group, which only the executor can compute.</summary>
    /// <param name="call">The call, whose name the registry knows as an aggregate taking that many arguments.</param>
    /// <returns>The value.</returns>
    SqlValue ResolveAggregate(SqlFunctionCallExpression call);
}
