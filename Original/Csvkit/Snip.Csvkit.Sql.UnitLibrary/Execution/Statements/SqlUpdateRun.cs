using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// <c>UPDATE [OR conflict]</c> (<c>lang_update.html</c>). Names are checked before any row is read. The rows WHERE is true for are
/// all found before the first is written. Then, in scan order, each gets its new values and is written, so that a subquery in SET
/// that names the row sees what was written before it, while one that reads nothing outside itself runs once (observed;
/// <see cref="SqlKeptSubqueries"/>). Each is checked against the table as it is by then (observed: <c>SET a = a + 1</c> over a
/// UNIQUE column holding 1 and 2 fails). Where <c>UPDATE OR REPLACE</c> has moved another row to a later one's INTEGER PRIMARY KEY or
/// WITHOUT ROWID key, that row is what is changed again (observed). A view's rows go to its INSTEAD OF triggers.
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
        Func<IReadOnlyList<SqlFoundRow>> find = PlanOf(context, table, update);
        context = context.With(update.With);
        SqlChangedRows changed = SqlChangedRows.Plan(context, table, update.Returning);
        SqlRowUpdater updater = new(context, target, conflict);
        IReadOnlyList<SqlFoundRow> toWrite = find();
        target.Triggers.RequireRunnableFor(toWrite.Count);
        foreach (SqlFoundRow row in toWrite)
        {
            // A row a REPLACE or a trigger already deleted is not written.
            if (table.FindRowAt(row.RowId, row.Row) is long rowId)
            {
                updater.Update(row.ChangeOf(rowId), changed);
            }
        }

        return changed.Finish();
    }

    private static Func<IReadOnlyList<SqlFoundRow>> PlanOf(SqlStatementContext context, SqlTable table, SqlUpdateStatement update) =>
        update.From is SqlTableSource from
            ? new SqlUpdateFromRun(context.With(update.With), table, update, from).Find
            : PlanOfTableAlone(context.KeepingSubqueries().With(update.With), table, update);

    private static Func<IReadOnlyList<SqlFoundRow>> PlanOfTableAlone(SqlStatementContext context, SqlTable table, SqlUpdateStatement update)
    {
        SqlReferenceCheck references = new(context.Select.Environment.Functions);
        SqlTableRowScope names = new(context, table, update.Alias, 0, null);
        SqlRowAssignments assignments = SqlRowAssignments.Plan(table, update.Assignments, value => references.Check(value, names, false));
        references.Check(update.Where, names, false);
        return () => RowsOf(context, table, update, assignments);
    }

    private static List<SqlFoundRow> RowsOf(SqlStatementContext context, SqlTable table, SqlUpdateStatement update, SqlRowAssignments assignments)
    {
        List<SqlFoundRow> found = [];
        foreach (long rowId in table.RowIds)
        {
            if (update.Where is null || context.Evaluator.IsTrue(update.Where, ScopeOf(rowId)) == true)
            {
                found.Add(new SqlFoundRow(rowId, table.FindRow(rowId)!, ChangeOf));
            }
        }

        return found;

        SqlTableRowScope ScopeOf(long rowId) => new(context, table, update.Alias, rowId, table.FindRow(rowId));
        SqlRowChange ChangeOf(long rowId) => assignments.ChangeOf(rowId, context.Evaluator, ScopeOf(rowId));
    }
}
