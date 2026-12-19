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
        SqlTable table = context.Catalogue.RequireTable(delete.Table);
        SqlStatementRefusals.Refuse(delete.Returning.Count > 0, "RETURNING is not supported yet");
        context = context.With(delete.With);
        new SqlReferenceCheck(context.Select.Environment.Functions).Check(delete.Where, new SqlTableRowScope(context, table, delete.Alias, 0, null), false);
        long[] doomed = [.. table.RowIds.Where(rowId => delete.Where is null
            || context.Evaluator.IsTrue(delete.Where, new SqlTableRowScope(context, table, delete.Alias, rowId, table.FindRow(rowId))) == true)];
        foreach (long rowId in doomed)
        {
            context.Catalogue.RemoveRow(table, rowId);
        }

        return doomed.Length;
    }
}
