using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// <c>DELETE</c> (<c>lang_delete.html</c>): names are checked before any row is read; the rows WHERE is true for are all
/// found before the first is removed, so a subquery of the table sees it whole. Observed: a row that a trigger has by then deleted is neither deleted nor counted, and
/// what is by then at its rowid is deleted. A view's rows go to its INSTEAD OF triggers.
/// </summary>
internal static class SqlDeleteRun
{
    /// <summary>Deletes the rows; returns how many.</summary>
    internal static int Run(SqlStatementContext context, SqlDeleteStatement delete)
    {
        SqlWriteTarget target = SqlWriteTarget.Of(context, delete.Table, SqlTriggerEvent.Delete, [], null);
        SqlTable table = target.Table;
        context = context.With(delete.With);
        new SqlReferenceCheck(context.Select.Environment.Functions).Check(delete.Where, new SqlTableRowScope(context, table, delete.Alias, 0, null), false);
        SqlChangedRows changed = SqlChangedRows.Plan(context, table, delete.Returning);
        SqlTableRow[] doomed = [.. table.RowIds.Where(rowId => delete.Where is null
            || context.Evaluator.IsTrue(delete.Where, new SqlTableRowScope(context, table, delete.Alias, rowId, table.FindRow(rowId))) == true)
            .Select(rowId => new SqlTableRow(rowId, table.FindRow(rowId)!))];
        target.Triggers.RequireRunnableFor(doomed.Length);
        foreach (SqlTableRow row in doomed)
        {
            if (FindNow(table, row) is SqlTableRow found)
            {
                Delete(context, target, found, changed);
            }
        }

        return changed.Finish();
    }

    private static void Delete(SqlStatementContext context, SqlWriteTarget target, SqlTableRow row, SqlChangedRows changed)
    {
        SqlTable table = target.Table;
        if (!target.Triggers.RunBefore(table, row, null) || FindNow(table, row) is not SqlTableRow left)
        {
            return;
        }

        if (!table.IsViewRows)
        {
            context.Catalogue.RemoveRow(table, left.RowId);
        }

        changed.Add(row);
        target.Triggers.RunAfter(table, row, null);
    }

    // The row that is by now where one was found, or null.
    private static SqlTableRow? FindNow(SqlTable table, SqlTableRow found) =>
        table.FindRowAt(found.RowId, [.. found.Values]) is long rowId ? new SqlTableRow(rowId, table.FindRow(rowId)!) : null;
}
