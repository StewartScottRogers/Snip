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
    internal static int[] Of(SqlTable table, IEnumerable<string> names, Func<string, string> unknown) =>
        [.. names.Select(name => Of(table, name) ?? throw new SqlException(unknown(name)))];

    private static int? Of(SqlTable table, string name)
    {
        int column = table.FindColumn(name);
        if (column >= 0)
        {
            return column;
        }

        return SqlTableRowScope.IsRowIdName(name) ? table.Key.AliasColumn ?? RowId : null;
    }
}
