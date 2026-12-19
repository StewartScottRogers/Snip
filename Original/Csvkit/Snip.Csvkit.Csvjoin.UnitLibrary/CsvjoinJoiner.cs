using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Arguments.Common;

namespace Snip.Csvkit.Csvjoin;

/// <summary>
/// csvjoin's <c>main</c> after the tables are read (<c>csvkit/utilities/csvjoin.py</c> lines 84-116): each
/// <c>-c</c> name matched in its own table, then the tables joined in the order the join kind asks for.
/// </summary>
internal static class CsvjoinJoiner
{
    /// <summary>Joins <paramref name="tables"/>.</summary>
    /// <param name="tables">The tables, one per file, in order.</param>
    /// <param name="kind">The join.</param>
    /// <param name="joinColumnNames">One <c>-c</c> name or number per table, or <see langword="null"/> without <c>-c</c>.</param>
    /// <param name="warnings">Where agate's warnings go.</param>
    /// <returns>The joined table.</returns>
    /// <exception cref="ColumnIdentifierException">A name matches no column of its table.</exception>
    public static AgateTable Join(IReadOnlyList<AgateTable> tables, CsvjoinKind kind, IReadOnlyList<string>? joinColumnNames, AgateWarnings warnings)
    {
        IReadOnlyList<int> ids = JoinColumnIds(tables, joinColumnNames);
        return kind switch
        {
            CsvjoinKind.Sequential => Fold(tables[0], tables.Skip(1), (joined, table, _) => AgateTableJoin.Join(joined, table, null, inner: false, fullOuter: true, warnings)),
            CsvjoinKind.Right => JoinRight(tables, ids, warnings),
            _ => Fold(tables[0], tables.Skip(1), (joined, table, i) => AgateTableJoin.Join(joined, table, (ids[0], ids[i + 1]), kind == CsvjoinKind.Inner, kind == CsvjoinKind.Outer, warnings)),
        };
    }

    /// <summary>Lines 84-88: <c>match_column_identifier(table.column_names, name)</c>, always 1-based (csvjoin ignores <c>--zero</c>).</summary>
    private static List<int> JoinColumnIds(IReadOnlyList<AgateTable> tables, IReadOnlyList<string>? joinColumnNames) =>
        joinColumnNames is null
            ? []
            : [.. tables.Select((table, i) => ColumnIdentifiers.Match(new ColumnNames([.. table.ColumnNames], isTuple: true), joinColumnNames[i], 1))];

    /// <summary>Lines 96-104: from the last table, left outer joins to each earlier one, right to left.</summary>
    private static AgateTable JoinRight(IReadOnlyList<AgateTable> tables, IReadOnlyList<int> ids, AgateWarnings warnings) =>
        Fold(tables[^1], tables.Take(tables.Count - 1).Reverse(), (joined, table, i) => AgateTableJoin.Join(joined, table, (ids[^1], ids[^(i + 2)]), inner: false, fullOuter: false, warnings));

    private static AgateTable Fold(AgateTable first, IEnumerable<AgateTable> rest, Func<AgateTable, AgateTable, int, AgateTable> join)
    {
        AgateTable joined = first;
        int i = 0;
        foreach (AgateTable table in rest)
        {
            joined = join(joined, table, i++);
        }

        return joined;
    }
}
