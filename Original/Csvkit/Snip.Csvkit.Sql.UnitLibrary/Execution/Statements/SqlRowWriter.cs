using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// Writes one new or changed row after checking its constraints in SQLite's order: NOT NULL in column order, CHECK, the
/// rowid, then the UNIQUE constraints and indexes (<c>lang_conflict.html</c>; observed). Each failure is resolved by the
/// statement's <c>OR</c>, else the constraint's ON CONFLICT, else ABORT: IGNORE skips the row; REPLACE deletes the rows in
/// the way, gives NOT NULL its DEFAULT, and is ABORT for CHECK; FAIL keeps the statement's earlier changes; ROLLBACK also
/// undoes the open transaction.
/// </summary>
internal sealed class SqlRowWriter(SqlStatementContext context, SqlTable table, SqlConflictResolution? statementConflict)
{
    /// <summary>Checks and writes a row; false when IGNORE skipped it.</summary>
    /// <param name="oldRowId">The row's rowid before an UPDATE, or null for an INSERT.</param>
    /// <param name="rowId">The row's rowid.</param>
    /// <param name="row">The row's values, stored with each column's affinity.</param>
    internal bool Write(long? oldRowId, long rowId, SqlValue[] row)
    {
        if (!PassesConstraints(oldRowId, rowId, row))
        {
            return false;
        }

        if (oldRowId is long old && old != rowId)
        {
            context.Catalogue.RemoveRow(table, old);
        }

        context.Catalogue.PutRow(table, rowId, row);
        return true;
    }

    private bool PassesConstraints(long? oldRowId, long rowId, SqlValue[] row)
    {
        return PassesNotNull(row) && PassesChecks(rowId, row) && PassesRowId(oldRowId, rowId) && PassesUniqueIndexes(oldRowId, rowId, row);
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

    private bool PassesRowId(long? oldRowId, long rowId)
    {
        if (rowId == oldRowId || table.FindRow(rowId) is null)
        {
            return true;
        }

        string column = table.Key.AliasColumn is int alias ? table.Columns[alias].Name : "rowid";
        return ResolveUnique(statementConflict ?? table.Key.OnConflict, rowId, $"{table.Name}.{column}");
    }

    private bool PassesUniqueIndexes(long? oldRowId, long rowId, SqlValue[] row)
    {
        foreach (SqlUniqueIndex index in table.UniqueIndexesInCheckOrder.ToArray())
        {
            if (index.FindConflict(index.KeyOf(rowId, row), oldRowId) is long conflict
                && !ResolveUnique(statementConflict ?? index.OnConflict, conflict, index.Label))
            {
                return false;
            }
        }

        return true;
    }

    private bool ResolveUnique(SqlConflictResolution? resolution, long conflictingRowId, string label)
    {
        if (resolution == SqlConflictResolution.Replace)
        {
            context.Catalogue.RemoveRow(table, conflictingRowId);
            return true;
        }

        return Resolve(resolution ?? SqlConflictResolution.Abort, $"UNIQUE constraint failed: {label}");
    }

    // IGNORE skips the row; anything else is the constraint's error, after FAIL marks the changes kept or ROLLBACK
    // undoes the open transaction (ABORT's undo is the executor's, as for every other error).
    private bool Resolve(SqlConflictResolution resolution, string message)
    {
        if (resolution == SqlConflictResolution.Ignore)
        {
            return false;
        }

        context.KeepsChangesOnError = resolution == SqlConflictResolution.Fail;
        if (resolution == SqlConflictResolution.Rollback && context.Catalogue.Transaction.IsActive)
        {
            context.Catalogue.Transaction.RollbackOpenTransaction();
        }

        throw new SqlException(message, PythonSqliteErrorClass.IntegrityError);
    }
}
