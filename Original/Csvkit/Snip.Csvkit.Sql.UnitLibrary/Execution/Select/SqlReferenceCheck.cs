using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Functions.Registry;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// Checks an expression's names before any row is read, as SQLite does when it prepares a statement, so an error is
/// raised even over no rows (observed, sqlite3 3.50.4): each subexpression first, left to right, then the node itself:
/// <c>no such column: name</c>, <c>ambiguous column name: name</c>, <c>no such function: name</c>,
/// <c>wrong number of arguments to function name()</c>, and <c>misuse of aggregate function name()</c> where no
/// aggregate may stand (WHERE, ON, LIMIT, OFFSET, and inside another aggregate's arguments, ORDER BY or FILTER, whose
/// names are checked too). A subquery's names are checked when it runs, unless <paramref name="visit"/> looks into it.
/// </summary>
/// <param name="functions">The functions calls reach.</param>
/// <param name="visit">Called with every expression once it is checked and the scope it is in, or null.</param>
internal sealed class SqlReferenceCheck(SqlFunctionRegistry functions, Action<SqlExpression, ISqlEvaluationScope>? visit = null)
{
    /// <summary>True once an aggregate call was seen where one may stand: the select core then groups its rows.</summary>
    internal bool SawAggregate => LastAggregate is not null;

    /// <summary>The last aggregate call seen where one may stand, or null: SQLite's <c>misuse of aggregate: name()</c> names it.</summary>
    internal SqlFunctionCallExpression? LastAggregate { get; private set; }

    /// <summary>
    /// True when the call is to an aggregate function: the choice <see cref="SqlFunctionCallEvaluator"/> makes, where a
    /// scalar taking exactly that many arguments, or any number when no aggregate takes exactly that many, wins.
    /// </summary>
    /// <param name="call">The call.</param>
    /// <param name="functions">The functions calls reach.</param>
    /// <returns>False for a scalar call and for a function no one knows.</returns>
    internal static bool IsAggregateCall(SqlFunctionCallExpression call, SqlFunctionRegistry functions)
    {
        IAggregateFunction? aggregate = functions.TryFindAggregate(call.Name, call.Arguments.Count, out IAggregateFunction? found) ? found : null;
        IScalarFunction? scalar = functions.TryFindScalar(call.Name, call.Arguments.Count, call.IsStar, out IScalarFunction? named) ? named : null;
        return aggregate is not null && (scalar is null || PrefersAggregate(scalar, aggregate));
    }

    /// <summary>Checks an expression, if there is one.</summary>
    /// <param name="expression">The expression, or null.</param>
    /// <param name="scope">The scope its names resolve in, which only resolves and reads no value.</param>
    /// <param name="aggregatesAllowed">True where an aggregate call may stand: the result columns, HAVING and ORDER BY.</param>
    /// <exception cref="SqlException">A name does not resolve, or an aggregate stands where none may.</exception>
    internal void Check(SqlExpression? expression, ISqlEvaluationScope scope, bool aggregatesAllowed)
    {
        if (expression is null)
        {
            return;
        }

        SqlFunctionCallExpression? aggregate = AggregateOrNull(expression);
        CheckChildren(expression, aggregate, scope, aggregatesAllowed && aggregate is null);
        if (aggregate is not null)
        {
            LastAggregate = aggregatesAllowed ? aggregate : throw new SqlException($"misuse of aggregate function {aggregate.Name}()");
        }
        else
        {
            CheckNonAggregate(expression, scope);
        }

        visit?.Invoke(expression, scope);
    }

    private SqlFunctionCallExpression? AggregateOrNull(SqlExpression expression) =>
        expression is SqlFunctionCallExpression call && IsAggregateCall(call, functions) ? call : null;

    private void CheckChildren(SqlExpression expression, SqlFunctionCallExpression? aggregate, ISqlEvaluationScope scope, bool aggregatesAllowed)
    {
        foreach (SqlExpression child in SqlExpressionChildren.Of(expression).Concat(ClausesOf(aggregate)))
        {
            Check(child, scope, aggregatesAllowed);
        }
    }

    private void CheckNonAggregate(SqlExpression expression, ISqlEvaluationScope scope)
    {
        if (expression is SqlColumnExpression column)
        {
            SqlColumnResolver.Resolve(column, scope);
        }
        else if (expression is SqlFunctionCallExpression call)
        {
            RequireScalar(call);
        }
    }

    // An aggregate's ORDER BY terms and FILTER condition are its own: their names are checked, and no aggregate may
    // stand in them (observed, sqlite3 3.50.4).
    private static IEnumerable<SqlExpression> ClausesOf(SqlFunctionCallExpression? aggregate) => aggregate is null
        ? []
        : [.. aggregate.OrderBy.Select(term => term.Expression), .. new[] { aggregate.Filter }.OfType<SqlExpression>()];

    private void RequireScalar(SqlFunctionCallExpression call)
    {
        if (!functions.TryFindScalar(call.Name, call.Arguments.Count, call.IsStar, out _))
        {
            throw new SqlException(functions.HasName(call.Name)
                ? $"wrong number of arguments to function {call.Name}()"
                : $"no such function: {call.Name}");
        }
    }

    private static bool PrefersAggregate(IScalarFunction scalar, IAggregateFunction aggregate) =>
        scalar.ArgumentCount == SqlFunctionRegistry.AnyArgumentCount
            && aggregate.ArgumentCount != SqlFunctionRegistry.AnyArgumentCount;
}
