using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// <c>UPDATE [OR conflict]</c> (<c>lang_update.html</c>). Names are checked before any row is read. Every row WHERE is
/// true for gets its new values from its old ones, all computed before the first is written; then the rows are written
/// in rowid order, each checked against the table as it is by then (observed: <c>SET a = a + 1</c> over a UNIQUE column
/// holding 1 and 2 fails). Of two SETs of one column the last wins (observed).
/// </summary>
internal static class SqlUpdateRun
{
    /// <summary>Updates the rows; returns how many were written.</summary>
    internal static int Run(SqlStatementContext context, SqlUpdateStatement update)
    {
        SqlTable table = context.Catalogue.RequireTable(update.Table);
        SqlStatementRefusals.Refuse(update.From is not null, "UPDATE FROM is not supported yet");
        SqlStatementRefusals.Refuse(update.Returning.Count > 0, "RETURNING is not supported yet");
        context = context.With(update.With);
        SqlAssignmentPlan[] assignments = [.. update.Assignments.Select(assignment => SqlAssignmentPlan.Of(table, assignment))];
        SqlReferenceCheck references = new(context.Select.Environment.Functions);
        SqlTableRowScope names = new(context, table, update.Alias, 0, null);
        foreach (SqlAssignmentPlan assignment in assignments)
        {
            references.Check(assignment.Value, names, false);
        }

        references.Check(update.Where, names, false);
        List<(long RowId, SqlValue? NewRowId, SqlValue[] Row)> changes = [];
        foreach (long rowId in table.RowIds.ToArray())
        {
            SqlTableRowScope scope = new(context, table, update.Alias, rowId, table.FindRow(rowId));
            if (update.Where is null || context.Evaluator.IsTrue(update.Where, scope) == true)
            {
                changes.Add(Changed(context, table, assignments, scope, rowId));
            }
        }

        return Write(context, table, update.OrConflict, changes);
    }

    private static (long RowId, SqlValue? NewRowId, SqlValue[] Row) Changed(
        SqlStatementContext context,
        SqlTable table,
        SqlAssignmentPlan[] assignments,
        SqlTableRowScope scope,
        long rowId)
    {
        SqlValue[] row = [.. table.FindRow(rowId)!];
        SqlValue? newRowId = null;
        foreach (SqlAssignmentPlan assignment in assignments)
        {
            SqlValue[] values = assignment.Evaluate(context.Evaluator, scope);
            for (int index = 0; index < values.Length; index++)
            {
                int target = assignment.Targets[index];
                if (target == SqlColumnTargets.RowId || target == table.Key.AliasColumn)
                {
                    newRowId = values[index];
                }

                if (target != SqlColumnTargets.RowId)
                {
                    row[target] = values[index];
                }
            }
        }

        return (rowId, newRowId, row);
    }

    // A row a REPLACE already deleted is not written. A rowid set to NULL is "datatype mismatch" (observed).
    private static int Write(SqlStatementContext context, SqlTable table, SqlConflictResolution? orConflict, List<(long RowId, SqlValue? NewRowId, SqlValue[] Row)> changes)
    {
        SqlRowWriter writer = new(context, table, orConflict);
        int written = 0;
        foreach ((long rowId, SqlValue? newRowIdValue, SqlValue[] row) in changes)
        {
            if (table.FindRow(rowId) is null)
            {
                continue;
            }

            long newRowId = newRowIdValue is null ? rowId : SqlRowIds.FromValue(newRowIdValue);
            SqlStoredRows.Store(table, newRowId, row);
            written += writer.Write(rowId, newRowId, row) ? 1 : 0;
        }

        return written;
    }
}
