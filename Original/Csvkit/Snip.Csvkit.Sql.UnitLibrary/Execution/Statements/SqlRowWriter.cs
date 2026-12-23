using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// Writes one new or changed row after checking its constraints in SQLite's order: NOT NULL in column order, CHECK, the
/// rowid, then the UNIQUE constraints and indexes (<c>lang_conflict.html</c>; observed). Each failure is resolved by the
/// statement's <c>OR</c>, else the constraint's ON CONFLICT, else ABORT: IGNORE skips the row; REPLACE deletes the rows in
/// the way, gives NOT NULL its DEFAULT, and is ABORT for CHECK; FAIL keeps the statement's earlier changes; ROLLBACK also
/// undoes the open transaction. An upsert's clause, where one covers what is not unique, acts instead.
/// </summary>
/// <param name="context">The statement.</param>
/// <param name="table">The table written to.</param>
/// <param name="statementConflict">The statement's <c>OR</c>, or null.</param>
/// <param name="upserts">An INSERT's ON CONFLICT clauses, or null.</param>
internal sealed class SqlRowWriter(SqlStatementContext context, SqlTable table, SqlConflictResolution? statementConflict, SqlUpsertPlan? upserts)
{
    private readonly IReadOnlyList<SqlUniqueConstraint> checkOrder = upserts?.CheckOrder ?? SqlUniqueConstraint.InCheckOrder(table);

    /// <summary>Applies the columns' affinities to a changed row, then checks and writes it.</summary>
    /// <returns>The row as written, or null when IGNORE skipped it.</returns>
    /// <exception cref="SqlException">A constraint fails, or <c>datatype mismatch</c> for a rowid set to NULL or no integer (observed).</exception>
    internal SqlTableRow? Write(SqlRowChange change)
    {
        long rowId = change.NewRowId is null ? change.RowId : SqlRowIds.FromValue(change.NewRowId);
        SqlStoredRows.Store(table, rowId, change.Row);
        return Write(change.RowId, rowId, change.Row);
    }

    /// <summary>Checks and writes a row.</summary>
    /// <param name="oldRowId">The row's rowid before an UPDATE, or null for an INSERT.</param>
    /// <param name="rowId">The row's rowid.</param>
    /// <param name="row">The row's values, stored with each column's affinity.</param>
    /// <returns>The row as written, or as an upsert updated the one in its way; null when it was skipped.</returns>
    internal SqlTableRow? Write(long? oldRowId, long rowId, SqlValue[] row)
    {
        if (!PassesNotNull(row) || !PassesChecks(rowId, row))
        {
            return null;
        }

        foreach (SqlUniqueConstraint constraint in checkOrder)
        {
            if (constraint.FindConflict(table, oldRowId, rowId, row) is long conflict && !Clears(constraint, conflict, rowId, row, out SqlTableRow? updated))
            {
                return updated;
            }
        }

        return Put(oldRowId, rowId, row);
    }

    // Whether the row can still be written: not when an upsert's clause took the conflict or IGNORE skips the row.
    private bool Clears(SqlUniqueConstraint constraint, long conflict, long rowId, SqlValue[] row, out SqlTableRow? updated)
    {
        SqlUpsertAction? action = upserts?.ActionFor(constraint);
        updated = action?.Take(conflict, rowId, row);
        return action is null && ResolveUnique(constraint, conflict);
    }

    private SqlTableRow Put(long? oldRowId, long rowId, SqlValue[] row)
    {
        if (oldRowId is long old && old != rowId)
        {
            context.Catalogue.RemoveRow(table, old);
        }

        context.Catalogue.PutRow(table, rowId, row);
        return new SqlTableRow(rowId, row);
    }

    private bool PassesNotNull(SqlValue[] row)
    {
        for (int index = 0; index < row.Length; index++)
        {
            SqlColumnSchema column = table.Columns[index];
            if (column.IsNotNull && row[index].IsNull && !ResolveNotNull(column, row, index))
            {
                return false;
            }
        }

        return true;
    }

    private bool ResolveNotNull(SqlColumnSchema column, SqlValue[] row, int index)
    {
        SqlConflictResolution resolution = statementConflict ?? column.NotNullConflict ?? SqlConflictResolution.Abort;
        if (resolution == SqlConflictResolution.Replace)
        {
            row[index] = SqlDefaultValues.Of(context, table, index);
            if (!row[index].IsNull)
            {
                return true;
            }

            resolution = SqlConflictResolution.Abort;
        }

        return Resolve(resolution, $"NOT NULL constraint failed: {table.Name}.{column.Name}");
    }

    private bool PassesChecks(long rowId, SqlValue[] row)
    {
        SqlTableRowScope scope = new(context, table, null, rowId, row);
        foreach (SqlCheckRule check in table.Checks)
        {
            if (context.Evaluator.IsTrue(check.Condition, scope) == false)
            {
                SqlConflictResolution resolution = statementConflict ?? SqlConflictResolution.Abort;
                return Resolve(resolution == SqlConflictResolution.Replace ? SqlConflictResolution.Abort : resolution, $"CHECK constraint failed: {check.Label}");
            }
        }

        return true;
    }

    private bool ResolveUnique(SqlUniqueConstraint constraint, long conflictingRowId)
    {
        SqlConflictResolution resolution = statementConflict ?? constraint.OnConflictIn(table) ?? SqlConflictResolution.Abort;
        if (resolution == SqlConflictResolution.Replace)
        {
            context.Catalogue.RemoveRow(table, conflictingRowId);
            return true;
        }

        return Resolve(resolution, $"UNIQUE constraint failed: {constraint.LabelIn(table)}");
    }

    // IGNORE skips the row; anything else is the constraint's error, after FAIL marks the changes kept or ROLLBACK
    // undoes the open transaction (ABORT's undo is the executor's, as for every other error).
    private bool Resolve(SqlConflictResolution resolution, string message)
    {
        if (resolution == SqlConflictResolution.Ignore)
        {
            return false;
        }

        context.Outcome.KeepsChangesOnError = resolution == SqlConflictResolution.Fail;
        if (resolution == SqlConflictResolution.Rollback && context.Catalogue.Transaction.IsActive)
        {
            context.Catalogue.Transaction.RollbackOpenTransaction();
        }

        throw new SqlException(message, PythonSqliteErrorClass.IntegrityError);
    }
}
