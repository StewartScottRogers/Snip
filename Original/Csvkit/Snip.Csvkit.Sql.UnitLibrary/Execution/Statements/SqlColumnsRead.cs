using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>What of a table's row an expression's value depends on, which decides whether an UPDATE is held to a key or a CHECK.</summary>
internal static class SqlColumnsRead
{
    /// <summary>
    /// The columns the expressions name, those that a generated column among them is computed from, and
    /// <see cref="SqlColumnTargets.RowId"/> where one names a rowid that is no column.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <param name="expressions">The expressions; a null one reads nothing.</param>
    internal static HashSet<int> By(SqlTable table, IEnumerable<SqlExpression?> expressions)
    {
        HashSet<int> read = [.. expressions.SelectMany(expression => NamedIn(table, expression))];
        Stack<int> unread = new(read);
        while (unread.TryPop(out int column))
        {
            SqlExpression? computedFrom = column == SqlColumnTargets.RowId ? null : table.Columns[column].Generated;
            foreach (int needed in NamedIn(table, computedFrom).Where(read.Add))
            {
                unread.Push(needed);
            }
        }

        return read;
    }

    // Everything where there is a subquery, which Snip takes in a partial index's WHERE: what it reads is not looked into.
    private static IEnumerable<int> NamedIn(SqlTable table, SqlExpression? expression)
    {
        if (expression is null)
        {
            return [];
        }

        return SqlExpressionRules.HasSubquery(expression)
            ? Enumerable.Range(SqlColumnTargets.RowId, table.Columns.Count + 1)
            : SqlExpressionRules.Nodes(expression).OfType<SqlColumnExpression>().Select(name => Find(table, name.Name)).OfType<int>();
    }

    // Null for a word that is neither, such as TRUE.
    private static int? Find(SqlTable table, string name)
    {
        int column = table.FindColumn(name);
        return column >= 0 ? column : table.IsRowIdName(name) ? table.Key.AliasColumn ?? SqlColumnTargets.RowId : null;
    }
}
