using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// <c>DELETE</c> (<c>lang_delete.html</c>): names are checked before any row is read; the rows WHERE is true for are all
/// found before the first is removed, so a subquery of the table sees it whole.
/// </summary>
internal static class SqlDeleteRun
{
    /// <summary>Deletes the rows; returns how many.</summary>
    internal static int Run(SqlStatementContext context, SqlDeleteStatement delete)
    {
        SqlTable table = context.RequireTable(delete.Table);
        context = context.With(delete.With);
        new SqlReferenceCheck(context.Select.Environment.Functions).Check(delete.Where, new SqlTableRowScope(context, table, delete.Alias, 0, null), false);
        SqlChangedRows changed = SqlChangedRows.Plan(context, table, delete.Returning);
        long[] doomed = [.. table.RowIds.Where(rowId => delete.Where is null
            || context.Evaluator.IsTrue(delete.Where, new SqlTableRowScope(context, table, delete.Alias, rowId, table.FindRow(rowId))) == true)];
        if (doomed.Length > 0)
        {
            table.RequireNoTrigger();
        }

        foreach (long rowId in doomed)
        {
            SqlTableRow removed = new(rowId, table.FindRow(rowId)!);
            context.Catalogue.RemoveRow(table, rowId);
            changed.Add(removed);
        }

        return changed.Finish();
    }
}
