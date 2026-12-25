using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// The DO NOTHING or DO UPDATE of one ON CONFLICT clause (<c>lang_upsert.html</c>). DO UPDATE reads the row in the way by
/// the table's name or alias and the row that could not be inserted as <c>excluded</c>, with its affinities, defaults and
/// rowid; what the update itself runs into is always ABORT, in the UPDATE triggers it fires too (observed).
/// </summary>
internal sealed class SqlUpsertAction
{
    private const string ExcludedName = "excluded";

    private readonly SqlStatementContext context;
    private readonly SqlTable table;
    private readonly string? alias;
    private readonly SqlRowAssignments? assignments;
    private readonly SqlRowUpdater? updater;
    private readonly SqlExpression? where;

    /// <summary>Checks the names of a clause's SETs and WHERE.</summary>
    internal SqlUpsertAction(SqlStatementContext context, SqlTable table, string? alias, SqlUpsertClause clause)
    {
        this.context = context;
        this.table = table;
        this.alias = alias;
        where = clause.UpdateWhere;
        if (clause.Updates is SqlList<SqlAssignment> updates)
        {
            SqlReferenceCheck references = new(context.Select.Environment.Functions);
            SqlTableRowScope names = ScopeOf(0, null, 0, null);
            assignments = SqlRowAssignments.Plan(table, updates, value => references.Check(value, names, false));
            references.Check(where, names, false);
            string[] columns = [.. updates.SelectMany(update => update.Columns)];
            SqlRowTriggers triggers = new(context, table, SqlTriggerEvent.Update, columns, SqlConflictResolution.Abort);
            updater = new SqlRowUpdater(context, new SqlWriteTarget(table, triggers), SqlConflictResolution.Abort);
        }
    }

    /// <summary>Acts on a row that could not be inserted.</summary>
    /// <param name="conflictingRowId">The rowid of the row in the way.</param>
    /// <param name="rowId">The rowid the new row would have had.</param>
    /// <param name="row">The new row's values as they would have been stored.</param>
    /// <returns>The row as updated, or null when nothing was done.</returns>
    internal SqlTableRow? Take(long conflictingRowId, long rowId, SqlValue[] row)
    {
        if (assignments is null)
        {
            return null;
        }

        SqlTableRowScope scope = ScopeOf(conflictingRowId, table.FindRow(conflictingRowId), rowId, row);
        return where is null || context.Evaluator.IsTrue(where, scope) == true
            ? updater!.Update(assignments.ChangeOf(conflictingRowId, context.Evaluator, scope), null)
            : null;
    }

    private SqlTableRowScope ScopeOf(long conflictingRowId, SqlValue[]? conflictingRow, long rowId, SqlValue[]? row) =>
        new(context, table, alias, conflictingRowId, conflictingRow)
        {
            Outer = new SqlTableRowScope(context, table, ExcludedName, rowId, row) { AnswersToSchema = false },
        };
}
