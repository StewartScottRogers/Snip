using Snip.Csvkit.Sql.Ast;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// The columns an INSERT's column list or an UPDATE's SET names: each a column's position, or <see cref="RowId"/> for
/// <c>rowid</c>, <c>oid</c> or <c>_rowid_</c> when no column takes that name. In a table with an INTEGER PRIMARY KEY
/// those names are that column.
/// </summary>
internal static class SqlColumnTargets
{
    /// <summary>The target of the rowid of a table with no INTEGER PRIMARY KEY.</summary>
    internal const int RowId = -1;

    /// <summary>Each name's target, else the error <paramref name="unknown"/> makes of the name.</summary>
    /// <param name="table">The table written to.</param>
    /// <param name="names">The names, checked in turn.</param>
    /// <param name="write">What the statement does to the columns, as the message about a generated one says it.</param>
    /// <param name="unknown">The message for a name the table has not.</param>
    /// <exception cref="SqlException"><c>cannot UPDATE generated column "b"</c>, or the table has no such column.</exception>
    internal static int[] Of(SqlTable table, IEnumerable<string> names, string write, Func<string, string> unknown) =>
        [.. names.Select(name => Of(table, name, write) ?? throw new SqlException(unknown(name)))];

    /// <summary>The columns an INSERT without a column list gives values for: all but the generated ones.</summary>
    internal static int[] WithoutList(SqlTable table) =>
        [.. Enumerable.Range(0, table.Columns.Count).Where(column => !table.Columns[column].IsGenerated)];

    private static int? Of(SqlTable table, string name, string write)
    {
        int column = table.FindColumn(name);
        if (column >= 0)
        {
            return table.Columns[column].IsGenerated
                ? throw new SqlException($"cannot {write} generated column \"{table.Columns[column].Name}\"")
                : column;
        }

        return table.IsRowIdName(name) ? table.Key.AliasColumn ?? RowId : null;
    }
}
