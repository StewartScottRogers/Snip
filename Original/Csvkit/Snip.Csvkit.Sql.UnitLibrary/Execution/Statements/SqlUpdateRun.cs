using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// <c>UPDATE [OR conflict]</c> (<c>lang_update.html</c>). Names are checked before any row is read. Every row WHERE is
/// true for gets its new values from its old ones, all computed before the first is written; then the rows are written
/// in scan order, each checked against the table as it is by then (observed: <c>SET a = a + 1</c> over a UNIQUE column
/// holding 1 and 2 fails). Where <c>UPDATE OR REPLACE</c> has moved another row to a later one's INTEGER PRIMARY KEY or WITHOUT
/// ROWID key, that row is what is changed again (observed).
/// </summary>
internal static class SqlUpdateRun
{
    /// <summary>Updates the rows; returns how many were written.</summary>
    internal static int Run(SqlStatementContext context, SqlUpdateStatement update)
    {
        SqlAssignmentPlan.RequireMatchingCounts(update.Assignments);
        SqlTable table = context.RequireTable(update.Table);
        context = context.With(update.With);
        Func<IReadOnlyList<SqlFoundRow>> find = PlanOf(context, table, update);
        SqlChangedRows changed = SqlChangedRows.Plan(context, table, update.Returning);
        SqlRowWriter writer = new(context, table, update.OrConflict, null);
        IReadOnlyList<SqlFoundRow> toWrite = find();
        if (toWrite.Count > 0)
        {
            table.RequireNoTrigger();
        }

        foreach (SqlFoundRow row in toWrite)
        {
            // A row a REPLACE already deleted is not written.
            if (table.FindRowAt(row.Change.RowId, row.Row) is long rowId)
            {
                changed.Add(writer.Write(ChangeAt(table, row, rowId)));
            }
        }

        return changed.Finish();
    }

    private static SqlRowChange ChangeAt(SqlTable table, SqlFoundRow row, long rowId) =>
        ReferenceEquals(table.FindRow(rowId), row.Row) ? row.Change : row.ChangeOf(rowId);

    private static Func<IReadOnlyList<SqlFoundRow>> PlanOf(SqlStatementContext context, SqlTable table, SqlUpdateStatement update) =>
        update.From is SqlTableSource from
            ? new SqlUpdateFromRun(context, table, update, from).Find
            : PlanOfTableAlone(context, table, update);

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
                found.Add(new SqlFoundRow(table.FindRow(rowId)!, ChangeOf(rowId), ChangeOf));
            }
        }

        return found;

        SqlTableRowScope ScopeOf(long rowId) => new(context, table, update.Alias, rowId, table.FindRow(rowId));
        SqlRowChange ChangeOf(long rowId) => assignments.ChangeOf(rowId, context.Evaluator, ScopeOf(rowId));
    }
}
