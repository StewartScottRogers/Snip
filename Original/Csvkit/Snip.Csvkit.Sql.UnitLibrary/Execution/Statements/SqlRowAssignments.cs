using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// Every SET of an UPDATE or of an upsert's DO UPDATE (<c>lang_update.html</c>, <c>lang_upsert.html</c>). Each value is
/// computed from the row as it was; of two SETs of one column the last wins (observed).
/// </summary>
internal sealed class SqlRowAssignments
{
    private readonly SqlTable table;
    private readonly SqlAssignmentPlan[] plans;
    private readonly HashSet<int> columnsSet;

    private SqlRowAssignments(SqlTable table, SqlAssignmentPlan[] plans)
    {
        this.table = table;
        this.plans = plans;
        columnsSet = [.. plans.SelectMany(plan => plan.Targets)];
    }

    /// <summary>
    /// Plans the SETs, checking each one's value and then its columns in turn (observed: <c>SET zz = nocol</c> is
    /// <c>no such column: nocol</c>).
    /// </summary>
    /// <param name="table">The table updated.</param>
    /// <param name="assignments">The SETs.</param>
    /// <param name="checkValue">Checks a value's names.</param>
    internal static SqlRowAssignments Plan(SqlTable table, SqlList<SqlAssignment> assignments, Action<SqlExpression> checkValue)
    {
        List<SqlAssignmentPlan> plans = [];
        foreach (SqlAssignment assignment in assignments)
        {
            checkValue(assignment.Value);
            plans.Add(SqlAssignmentPlan.Of(table, assignment));
        }

        return new SqlRowAssignments(table, [.. plans]);
    }

    /// <summary>Checks the names of every value.</summary>
    internal void CheckNames(SqlReferenceCheck references, ISqlEvaluationScope scope)
    {
        foreach (SqlAssignmentPlan plan in plans)
        {
            references.Check(plan.Value, scope, false);
        }
    }

    /// <summary>What the SETs make of the table's row with this rowid, their values read in the scope.</summary>
    internal SqlRowChange ChangeOf(long rowId, SqlExpressionEvaluator evaluator, ISqlEvaluationScope scope) =>
        ChangeOf(rowId, ValuesIn(evaluator, scope));

    /// <summary>The values the SETs assign, read in the scope: one per column set, in the SETs' order.</summary>
    internal SqlValue[] ValuesIn(SqlExpressionEvaluator evaluator, ISqlEvaluationScope scope) => [.. plans.SelectMany(plan => plan.Evaluate(evaluator, scope))];

    /// <summary>What the SETs make of the table's row with this rowid.</summary>
    /// <param name="rowId">The row's rowid.</param>
    /// <param name="values">The values of <see cref="ValuesIn"/>.</param>
    internal SqlRowChange ChangeOf(long rowId, SqlValue[] values)
    {
        SqlValue[] row = [.. table.FindRow(rowId)!];
        SqlValue? newRowId = null;
        foreach ((int target, SqlValue value) in plans.SelectMany(plan => plan.Targets).Zip(values))
        {
            if (target == SqlColumnTargets.RowId || target == table.Key.AliasColumn)
            {
                newRowId = value;
            }

            if (target != SqlColumnTargets.RowId)
            {
                row[target] = value;
            }
        }

        return new SqlRowChange(rowId, newRowId, row, columnsSet);
    }
}
