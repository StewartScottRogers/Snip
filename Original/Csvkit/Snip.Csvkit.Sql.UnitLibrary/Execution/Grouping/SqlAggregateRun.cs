using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Functions.Aggregates;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Grouping;

/// <summary>
/// Computes one aggregate call over one group's rows (<c>lang_aggfunc.html</c>, <c>lang_expr.html</c> section 15):
/// the rows its <c>FILTER (WHERE ...)</c> holds for, in the order of its own <c>ORDER BY</c> (stable, else scan order),
/// each row's arguments stepped into the function; <c>DISTINCT</c> steps each distinct argument once. <c>min</c>,
/// <c>max</c> and DISTINCT compare under the argument's collation: its COLLATE, else its column's, else BINARY.
/// </summary>
/// <param name="resolver">A frame of the core's WHERE scope that only resolves names, for the collations.</param>
internal sealed class SqlAggregateRun(SqlSelectFrame resolver)
{
    private readonly SqlExpressionEvaluator evaluator = resolver.Context.Executor.Evaluator;
    private readonly SqlFunctionRegistry functions = resolver.Context.Executor.Environment.Functions;

    /// <summary>The call's value over the rows.</summary>
    internal SqlValue Compute(SqlFunctionCallExpression call, IReadOnlyList<SqlSelectFrame> rows)
    {
        ISqlAggregateAccumulator accumulator = Start(call, CollationOf(call));
        foreach (SqlSelectFrame row in StepOrder(call, rows))
        {
            accumulator.Step(ArgumentsIn(call, row));
        }

        return accumulator.Finish();
    }

    /// <summary>
    /// A <c>min()</c> or <c>max()</c> call's value over the rows, with the row its query's bare columns read
    /// (<c>lang_select.html</c> section 2.5): the last row stepped while the value was still NULL or that changed it
    /// (observed, sqlite3 3.50.4: a tie keeps the earlier row, all NULLs give the last row), or null when no row was stepped.
    /// </summary>
    internal (SqlValue Value, SqlSelectFrame? BareRow) ComputeWithBareRow(SqlFunctionCallExpression call, IReadOnlyList<SqlSelectFrame> rows)
    {
        SqlCollation collation = CollationOf(call);
        SqlValueComparer comparer = new(collation);
        ISqlAggregateAccumulator accumulator = Start(call, collation);
        SqlSelectFrame? bareRow = null;
        foreach (SqlSelectFrame row in StepOrder(call, rows))
        {
            SqlValue before = accumulator.Finish();
            accumulator.Step(ArgumentsIn(call, row));
            bareRow = before.IsNull || comparer.Compare(before, accumulator.Finish()) != 0 ? row : bareRow;
        }

        return (accumulator.Finish(), bareRow);
    }

    private ISqlAggregateAccumulator Start(SqlFunctionCallExpression call, SqlCollation collation)
    {
        _ = functions.TryFindAggregate(call.Name, call.Arguments.Count, out IAggregateFunction? function);
        ISqlAggregateAccumulator accumulator = function is ICollatingAggregateFunction collating ? collating.Start(collation) : function!.Start();
        return call.IsDistinct ? new SqlDistinctAccumulator(accumulator, collation) : accumulator;
    }

    private SqlValue[] ArgumentsIn(SqlFunctionCallExpression call, SqlSelectFrame row) =>
        [.. call.Arguments.Select(argument => evaluator.Evaluate(argument, row))];

    private IEnumerable<SqlSelectFrame> StepOrder(SqlFunctionCallExpression call, IReadOnlyList<SqlSelectFrame> rows)
    {
        IEnumerable<SqlSelectFrame> kept = call.Filter is null ? rows : rows.Where(row => evaluator.IsTrue(call.Filter, row) == true);
        return call.OrderBy.Count == 0 ? kept : Ordered(call.OrderBy, kept);
    }

    private IEnumerable<SqlSelectFrame> Ordered(SqlList<SqlOrderingTerm> orderBy, IEnumerable<SqlSelectFrame> rows)
    {
        SqlOrderingTermPlan[] terms = [.. orderBy.Select(term => new SqlOrderingTermPlan(null, term.Expression, new SqlValueComparer(CollationOf(term.Expression)), term))];
        return rows
            .Select(row => (Row: row, Keys: terms.Select(term => evaluator.Evaluate(term.Expression!, row)).ToArray()))
            .OrderBy(pair => pair.Keys, Comparer<SqlValue[]>.Create((x, y) => CompareKeys(terms, x, y)))
            .Select(pair => pair.Row);
    }

    private static int CompareKeys(SqlOrderingTermPlan[] terms, SqlValue[] x, SqlValue[] y) =>
        terms.Select((term, index) => term.Compare(x[index], y[index])).FirstOrDefault(order => order != 0);

    private SqlCollation CollationOf(SqlFunctionCallExpression call) =>
        call.Arguments.Count == 0 ? SqlCollations.Binary : CollationOf(call.Arguments[0]);

    private SqlCollation CollationOf(SqlExpression expression)
    {
        string? explicitName = SqlComparisonCollation.ExplicitName(expression);
        return explicitName is not null
            ? SqlCollations.Find(explicitName)
            : SqlExpressionTraits.ColumnCollationOf(SqlColumnNames.WithoutCollate(expression), resolver) ?? SqlCollations.Binary;
    }
}
