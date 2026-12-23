using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// <c>UPDATE [OR conflict]</c> (<c>lang_update.html</c>). Names are checked before any row is read. Every row WHERE is
/// true for gets its new values from its old ones, all computed before the first is written; then the rows are written
/// in rowid order, each checked against the table as it is by then (observed: <c>SET a = a + 1</c> over a UNIQUE column
/// holding 1 and 2 fails).
/// </summary>
internal static class SqlUpdateRun
{
    /// <summary>Updates the rows; returns how many were written.</summary>
    internal static int Run(SqlStatementContext context, SqlUpdateStatement update)
    {
        SqlAssignmentPlan.RequireMatchingCounts(update.Assignments);
        SqlTable table = context.RequireTable(update.Table);
        context = context.With(update.With);
        Func<IReadOnlyList<SqlRowChange>> changes = update.From is SqlTableSource from
            ? new SqlUpdateFromRun(context, table, update, from).Changes
            : PlanOfTableAlone(context, table, update);
        SqlChangedRows changed = SqlChangedRows.Plan(context, table, update.Returning);
        SqlRowWriter writer = new(context, table, update.OrConflict, null);
        IReadOnlyList<SqlRowChange> toWrite = changes();
        if (toWrite.Count > 0)
        {
            table.RequireNoTrigger();
        }

        foreach (SqlRowChange change in toWrite)
        {
            // A row a REPLACE already deleted is not written.
            if (table.FindRow(change.RowId) is not null)
            {
                changed.Add(writer.Write(change));
            }
        }

        return changed.Finish();
    }

    private static Func<IReadOnlyList<SqlRowChange>> PlanOfTableAlone(SqlStatementContext context, SqlTable table, SqlUpdateStatement update)
    {
        SqlReferenceCheck references = new(context.Select.Environment.Functions);
        SqlTableRowScope names = new(context, table, update.Alias, 0, null);
        SqlRowAssignments assignments = SqlRowAssignments.Plan(table, update.Assignments, value => references.Check(value, names, false));
        references.Check(update.Where, names, false);
        return () => ChangesOf(context, table, update, assignments);
    }

    private static List<SqlRowChange> ChangesOf(SqlStatementContext context, SqlTable table, SqlUpdateStatement update, SqlRowAssignments assignments)
    {
        List<SqlRowChange> changes = [];
        foreach (long rowId in table.RowIds)
        {
            SqlTableRowScope scope = new(context, table, update.Alias, rowId, table.FindRow(rowId));
            if (update.Where is null || context.Evaluator.IsTrue(update.Where, scope) == true)
            {
                changes.Add(assignments.ChangeOf(rowId, context.Evaluator, scope));
            }
        }

        return changes;
    }
}
