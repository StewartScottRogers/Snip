using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>
/// A function call (sqlite.org <c>lang_expr.html</c> section 15): a scalar function from the registry is called with
/// its evaluated arguments, an <see cref="IStatementTimeFunction"/> also with the statement's time; an aggregate's value
/// comes from the scope. Messages observed from sqlite3 3.50.4, the name as written: <c>no such function: name</c>,
/// <c>wrong number of arguments to function name()</c> (also for <c>name(*)</c> of a scalar function, unless it is an
/// <see cref="IStatementTimeFunction"/> that takes no arguments), and <c>FILTER</c> or
/// <c>ORDER BY may not be used with non-aggregate name()</c>; DISTINCT is allowed on a scalar call.
/// </summary>
internal sealed class SqlFunctionCallEvaluator(SqlExpressionEvaluator evaluator, SqlFunctionRegistry functions)
{
    /// <summary>The call's value.</summary>
    /// <exception cref="SqlException">No function has that name, or none of that name takes that many arguments.</exception>
    internal SqlValue Evaluate(SqlFunctionCallExpression call, ISqlEvaluationScope scope)
    {
        int argumentCount = call.Arguments.Count;
        IScalarFunction? scalar = FindScalar(call, argumentCount);
        bool isAggregate = functions.TryFindAggregate(call.Name, argumentCount, out IAggregateFunction? aggregate);
        if (scalar is not null && !(isAggregate && PrefersAggregate(scalar, aggregate!)))
        {
            return InvokeScalar(scalar, call, scope);
        }

        if (isAggregate)
        {
            return scope.ResolveAggregate(call);
        }

        throw new SqlException(functions.HasName(call.Name)
            ? $"wrong number of arguments to function {call.Name}()"
            : $"no such function: {call.Name}");
    }

    /// <summary>Calls the scalar function an operator stands for, such as <c>regexp(Y, X)</c> for <c>X REGEXP Y</c>.</summary>
    /// <param name="name">The function's name.</param>
    /// <param name="operatorName">The operator as SQLite's messages name it, such as <c>REGEXP</c>.</param>
    /// <param name="arguments">The evaluated arguments.</param>
    /// <param name="unknownMessage">The error when no function has the name.</param>
    /// <exception cref="SqlException">
    /// <c>wrong number of arguments to function OPERATOR()</c> when the name is known with another argument count, else
    /// <paramref name="unknownMessage"/>.
    /// </exception>
    internal SqlValue Invoke(string name, string operatorName, IReadOnlyList<SqlValue> arguments, string unknownMessage)
    {
        if (functions.TryFindScalar(name, arguments.Count, out IScalarFunction? function))
        {
            return function.Invoke(arguments);
        }

        throw new SqlException(functions.HasName(name) ? $"wrong number of arguments to function {operatorName}()" : unknownMessage);
    }

    private SqlValue InvokeScalar(IScalarFunction scalar, SqlFunctionCallExpression call, ISqlEvaluationScope scope)
    {
        RejectAggregateClauses(call);
        SqlValue[] arguments = [.. call.Arguments.Select(argument => evaluator.Evaluate(argument, scope))];
        return SqlValueSize.Make(() => scalar is IStatementTimeFunction timed ? InvokeTimed(timed, arguments, scope) : scalar.Invoke(arguments));
    }

    // Observed: raised when the call reaches the clock, so a table may be made with date('now') and takes no row.
    private static SqlValue InvokeTimed(IStatementTimeFunction timed, SqlValue[] arguments, ISqlEvaluationScope scope) =>
        scope.DeterministicPlace is string place && timed.ReadsClock(arguments)
            ? throw new SqlException($"non-deterministic use of {timed.Name}() in {place}")
            : timed.Invoke(arguments, scope.StatementTime);


    // A function taking exactly the call's argument count wins over one taking any count, whichever kind it is:
    // max(x) is the aggregate, max(x, y) the scalar (lang_expr.html section 15).
    private static bool PrefersAggregate(IScalarFunction scalar, IAggregateFunction aggregate) =>
        scalar.ArgumentCount == SqlFunctionRegistry.AnyArgumentCount && aggregate.ArgumentCount != SqlFunctionRegistry.AnyArgumentCount;

    private IScalarFunction? FindScalar(SqlFunctionCallExpression call, int argumentCount) =>
        functions.TryFindScalar(call.Name, argumentCount, call.IsStar, out IScalarFunction? scalar) ? scalar : null;

    private static void RejectAggregateClauses(SqlFunctionCallExpression call)
    {
        if (call.Filter is not null)
        {
            throw new SqlException($"FILTER may not be used with non-aggregate {call.Name}()");
        }

        if (call.OrderBy.Count > 0)
        {
            throw new SqlException($"ORDER BY may not be used with non-aggregate {call.Name}()");
        }
    }
}
