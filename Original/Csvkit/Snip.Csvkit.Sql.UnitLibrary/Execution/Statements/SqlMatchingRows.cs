using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Execution.Select;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>The rows of its table that an UPDATE's or DELETE's WHERE is true for.</summary>
internal static class SqlMatchingRows
{
    /// <summary>
    /// Their rowids in scan order, found as they are read. WHERE is evaluated for each row, or only for those a key it names leaves
    /// (<see cref="SqlKeyLookup"/>).
    /// </summary>
    /// <param name="context">What evaluates WHERE.</param>
    /// <param name="table">The table.</param>
    /// <param name="alias">The table's alias, or null.</param>
    /// <param name="where">The WHERE, whose names are checked; null for every row.</param>
    /// <exception cref="SqlException">WHERE fails for a row.</exception>
    internal static IEnumerable<long> Find(SqlStatementContext context, SqlTable table, string? alias, SqlExpression? where)
    {
        if (where is null)
        {
            return table.RowIds;
        }

        SqlTableRowScope names = new(context, table, alias, 0, null);
        IEnumerable<long> candidates = new SqlKeyLookup(context.Evaluator, names, table, names.PlaceOf).Find(where) ?? (IEnumerable<long>)table.RowIds;
        return candidates.Where(rowId => context.Evaluator.IsTrue(where, new SqlTableRowScope(context, table, alias, rowId, table.FindRow(rowId))) == true);
    }
}
