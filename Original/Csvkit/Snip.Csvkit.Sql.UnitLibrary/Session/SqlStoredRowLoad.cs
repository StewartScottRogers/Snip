using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Execution.Statements;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Session;

/// <summary>
/// Puts rows a database file already holds in a table without checking NOT NULL, CHECK, UNIQUE or PRIMARY KEY, which SQLite
/// checks only when a row is written. No CHECK is evaluated. Each UNIQUE index still notes every row's key, so later
/// statements are held to it. A STRICT table's types are checked, on the values as the file has them: applying an affinity to
/// a value of another type would change the user's data unseen (ADR-0351). A WITHOUT ROWID table's PRIMARY KEY is checked too,
/// as it is what the file holds the rows by (ADR-0364).
/// </summary>
/// <param name="context">Evaluates constant defaults, and records what undoes each row.</param>
/// <param name="table">The table the rows are for.</param>
internal sealed class SqlStoredRowLoad(SqlStatementContext context, SqlTable table)
{
    private static readonly SqlLiteralKind[] ClockLiterals = [SqlLiteralKind.CurrentTime, SqlLiteralKind.CurrentDate, SqlLiteralKind.CurrentTimestamp];
    private static readonly SqlUnaryOperator[] Signs = [SqlUnaryOperator.Negate, SqlUnaryOperator.Positive];

    private readonly int[] recordColumns = table.RecordColumns;
    private readonly SqlValue?[] defaults = new SqlValue?[table.Columns.Count];

    /// <summary>
    /// Stores each row under its rowid, with its columns' affinities; a rowid given twice keeps the later row. A WITHOUT ROWID
    /// table's rows are given numbers for rowids, no two alike.
    /// </summary>
    /// <param name="rows">The rows, each with any number of values, in the order of a record (<see cref="SqlTable.RecordColumns"/>).</param>
    /// <returns>How many rows were given.</returns>
    /// <exception cref="SqlException">
    /// An expression of a UNIQUE index fails for a row, or <c>non-INT value in t.a</c>, in a STRICT table; or a WITHOUT ROWID table's
    /// row has no key of its own. That row is not stored.
    /// </exception>
    internal int Load(IEnumerable<SqlTableRow> rows)
    {
        int loaded = 0;
        foreach (SqlTableRow stored in rows)
        {
            SqlValue[] row = OneValuePerColumn(stored.Values);
            SqlStrictType.RequireStored(table, row);
            SqlStoredRows.StoreAsRead(table, stored.RowId, row);
            RequireOwnKey(row);
            Put(stored.RowId, row);
            loaded++;
        }

        if (table.LargestRowId is long largest)
        {
            SqlSequence.Note(context.Catalogue, table, largest);
        }

        return loaded;
    }

    // fileformat2.html 2.1: a record may be short, after ALTER TABLE ADD COLUMN; the columns it lacks take their defaults.
    // SQLite ignores values past the last column (observed). A STORED column a record lacks is NULL (observed), and a VIRTUAL
    // one, which no record has, stays null here until it is read.
    private SqlValue[] OneValuePerColumn(IReadOnlyList<SqlValue> values)
    {
        RequireWholeKey(values);
        SqlValue[] row = new SqlValue[table.Columns.Count];
        for (int position = 0; position < recordColumns.Length; position++)
        {
            int column = recordColumns[position];
            SqlValue value = position < values.Count ? values[position] : defaults[column] ??= DefaultOf(column);
            RequireSameValue(row[column], value);
            row[column] = value;
        }

        return row;
    }

    private void RequireWholeKey(IReadOnlyList<SqlValue> values)
    {
        if (values.Count < table.PrimaryKey?.Parts.Count)
        {
            throw new SqlException("a record is too short for its PRIMARY KEY");
        }
    }

    // A key may hold one column under two collations, and its record then has the value twice. Which one a damaged file means
    // nobody can say.
    private static void RequireSameValue(SqlValue? earlier, SqlValue value)
    {
        if (earlier is not null && !SqlValue.AreIdentical(earlier, value))
        {
            throw new SqlException("a record has two values for one column");
        }
    }

    // integrity_check's words for the first (observed). Affinities are applied by now: two keys the file holds apart, such as 1
    // and '1' in an INTEGER column, would be one row's here, and one of the rows would be lost.
    private void RequireOwnKey(SqlValue[] row)
    {
        if (table.PrimaryKey is not SqlPrimaryKey key)
        {
            return;
        }

        int unset = Array.FindIndex(recordColumns, 0, key.Parts.Count, column => row[column].IsNull);
        if (unset >= 0)
        {
            throw new SqlException($"NULL value in {table.Name}.{table.Columns[recordColumns[unset]].Name}");
        }

        if (key.FindRowLike(row) is not null)
        {
            throw new SqlException("two rows have the same PRIMARY KEY");
        }
    }

    // Observed: SQLite reads a missing value as NULL when the DEFAULT is anything but a constant. ALTER TABLE ADD COLUMN
    // refuses such a DEFAULT, so only a schema edited by hand has one, and it may be slow or fail: it is never evaluated.
    private SqlValue DefaultOf(int column) =>
        table.Columns[column].Default is SqlExpression value && IsConstant(value) ? SqlDefaultValues.Of(context, table, column) : SqlValue.Null;

    // Observed: a literal other than CURRENT_TIME and its kin, and a sign or CAST of a constant. The only column names a
    // DEFAULT may hold are TRUE and FALSE.
    private static bool IsConstant(SqlExpression expression) => expression switch
    {
        SqlLiteralExpression literal => !ClockLiterals.Contains(literal.Kind),
        SqlColumnExpression => true,
        SqlUnaryExpression unary => Signs.Contains(unary.Operator) && IsConstant(unary.Operand),
        SqlCastExpression cast => IsConstant(cast.Operand),
        _ => false,
    };

    private void Put(long rowId, SqlValue[] row)
    {
        try
        {
            context.Catalogue.PutRow(table, rowId, row);
        }
        catch (SqlException)
        {
            // An index's expression failed after the row was stored and before anything was recorded that would undo it.
            table.Remove(rowId);
            throw;
        }
    }
}
