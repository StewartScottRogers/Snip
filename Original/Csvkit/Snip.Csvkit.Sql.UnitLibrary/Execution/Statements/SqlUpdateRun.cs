using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// <c>UPDATE [OR conflict]</c> (<c>lang_update.html</c>). Names are checked before any row is read. Every row WHERE is
/// true for gets its new values from its old ones, all computed before the first is written; then the rows are written
/// in scan order, each checked against the table as it is by then (observed: <c>SET a = a + 1</c> over a UNIQUE column
/// holding 1 and 2 fails). Where <c>UPDATE OR REPLACE</c> has moved another row to a later one's INTEGER PRIMARY KEY or WITHOUT
/// ROWID key, that row is what is changed again (observed). When the table has triggers, a row's new values are computed as it is
/// written, from what the triggers of the rows before it left (observed). A view's rows go to its INSTEAD OF triggers.
/// </summary>
internal static class SqlUpdateRun
{
    /// <summary>Updates the rows; returns how many were written.</summary>
    internal static int Run(SqlStatementContext context, SqlUpdateStatement update)
    {
        SqlAssignmentPlan.RequireMatchingCounts(update.Assignments);
        SqlConflictResolution? conflict = context.ConflictFor(update.OrConflict);
        string[] columns = [.. update.Assignments.SelectMany(assignment => assignment.Columns)];
        SqlWriteTarget target = SqlWriteTarget.Of(context, update.Table, SqlTriggerEvent.Update, columns, conflict);
        SqlTable table = target.Table;
        context = context.With(update.With);
        Func<IReadOnlyList<SqlFoundRow>> find = PlanOf(context, target, update);
        SqlChangedRows changed = SqlChangedRows.Plan(context, table, update.Returning);
        SqlRowUpdater updater = new(context, target, conflict);
        IReadOnlyList<SqlFoundRow> toWrite = find();
        target.Triggers.RequireRunnableFor(toWrite.Count);
        foreach (SqlFoundRow row in toWrite)
        {
            // A row a REPLACE or a trigger already deleted is not written.
            if (table.FindRowAt(row.RowId, row.Row) is long rowId)
            {
                updater.Update(ChangeAt(table, row, rowId), changed);
            }
        }

        return changed.Finish();
    }

    private static SqlRowChange ChangeAt(SqlTable table, SqlFoundRow row, long rowId) =>
        row.Change is not null && ReferenceEquals(table.FindRow(rowId), row.Row) ? row.Change : row.ChangeOf(rowId);

    private static Func<IReadOnlyList<SqlFoundRow>> PlanOf(SqlStatementContext context, SqlWriteTarget target, SqlUpdateStatement update) =>
        update.From is SqlTableSource from
            ? new SqlUpdateFromRun(context, target.Table, update, from).Find
            : PlanOfTableAlone(context, target, update);

    private static Func<IReadOnlyList<SqlFoundRow>> PlanOfTableAlone(SqlStatementContext context, SqlWriteTarget target, SqlUpdateStatement update)
    {
        SqlTable table = target.Table;
        SqlReferenceCheck references = new(context.Select.Environment.Functions);
        SqlTableRowScope names = new(context, table, update.Alias, 0, null);
        SqlRowAssignments assignments = SqlRowAssignments.Plan(table, update.Assignments, value => references.Check(value, names, false));
        references.Check(update.Where, names, false);
        return () => RowsOf(context, target, update, assignments);
    }

    private static List<SqlFoundRow> RowsOf(SqlStatementContext context, SqlWriteTarget target, SqlUpdateStatement update, SqlRowAssignments assignments)
    {
        SqlTable table = target.Table;
        SqlKeptSubqueries? kept = target.Triggers.IsEmpty ? null : new SqlKeptSubqueries();
        List<SqlFoundRow> found = [];
        foreach (long rowId in table.RowIds)
        {
            if (update.Where is null || context.Evaluator.IsTrue(update.Where, ScopeOf(rowId)) == true)
            {
                found.Add(new SqlFoundRow(rowId, table.FindRow(rowId)!, kept is null ? ChangeOf(rowId) : null, ChangeOf));
            }
        }

        return found;

        SqlTableRowScope ScopeOf(long rowId) => new(context, table, update.Alias, rowId, table.FindRow(rowId)) { KeptSubqueries = kept };
        SqlRowChange ChangeOf(long rowId) => assignments.ChangeOf(rowId, context.Evaluator, ScopeOf(rowId));
    }
}
