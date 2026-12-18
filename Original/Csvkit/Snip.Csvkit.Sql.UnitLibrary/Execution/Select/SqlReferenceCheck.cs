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
/// aggregate may stand (WHERE, ON, LIMIT, OFFSET). A subquery's names are checked when it runs.
/// </summary>
/// <param name="functions">The functions calls reach.</param>
internal sealed class SqlReferenceCheck(SqlFunctionRegistry functions)
{
    /// <summary>True once an aggregate call was seen where one may stand: the select core then groups its rows.</summary>
    internal bool SawAggregate { get; private set; }

    /// <summary>Checks an expression, if there is one.</summary>
    /// <param name="expression">The expression, or null.</param>
    /// <param name="scope">The scope its names resolve in, which only resolves and reads no value.</param>
    /// <param name="aggregatesAllowed">True where an aggregate call may stand: the result columns and ORDER BY.</param>
    /// <exception cref="SqlException">A name does not resolve, or an aggregate stands where none may.</exception>
    internal void Check(SqlExpression? expression, ISqlEvaluationScope scope, bool aggregatesAllowed)
    {
        if (expression is null)
        {
            return;
        }

        foreach (SqlExpression child in SqlExpressionChildren.Of(expression))
        {
            Check(child, scope, aggregatesAllowed);
        }

        if (expression is SqlColumnExpression column)
        {
            SqlColumnResolver.Resolve(column, scope);
        }
        else if (expression is SqlFunctionCallExpression call && IsAggregate(call))
        {
            RequireAggregatesAllowed(call, aggregatesAllowed);
            SawAggregate = true;
        }
    }

    private static void RequireAggregatesAllowed(SqlFunctionCallExpression call, bool aggregatesAllowed)
    {
        if (!aggregatesAllowed)
        {
            throw new SqlException($"misuse of aggregate function {call.Name}()");
        }
    }

    // The same choice SqlFunctionCallEvaluator makes: a scalar taking exactly that many arguments, or any number when no
    // aggregate takes exactly that many, wins.
    private bool IsAggregate(SqlFunctionCallExpression call)
    {
        int argumentCount = call.Arguments.Count;
        IAggregateFunction? aggregate = functions.TryFindAggregate(call.Name, argumentCount, out IAggregateFunction? found) ? found : null;
        IScalarFunction? scalar = FindScalar(call, argumentCount);
        if (scalar is not null && !PrefersAggregate(scalar, aggregate))
        {
            return false;
        }

        return aggregate is not null ? true : throw UnknownFunction(call);
    }

    private IScalarFunction? FindScalar(SqlFunctionCallExpression call, int argumentCount) =>
        !call.IsStar && functions.TryFindScalar(call.Name, argumentCount, out IScalarFunction? scalar) ? scalar : null;

    private static bool PrefersAggregate(IScalarFunction scalar, IAggregateFunction? aggregate) =>
        aggregate is not null
            && scalar.ArgumentCount == SqlFunctionRegistry.AnyArgumentCount
            && aggregate.ArgumentCount != SqlFunctionRegistry.AnyArgumentCount;

    private SqlException UnknownFunction(SqlFunctionCallExpression call) => new(functions.HasName(call.Name)
        ? $"wrong number of arguments to function {call.Name}()"
        : $"no such function: {call.Name}");
}
