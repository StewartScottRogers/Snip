namespace Snip.Csvkit.Agate.Table;

/// <summary>
/// agate 1.14.2's <c>Table.join</c> (<c>agate/table/join.py</c>) for csvjoin's calls: on a column index of each
/// table, or on row number when no key is given, as a left outer, inner or full outer join. Right-hand column
/// names already on the left get <c>2</c> appended; outside a full outer join the right key column is left out.
/// </summary>
public static class AgateTableJoin
{
    /// <summary>Joins <paramref name="right"/> to <paramref name="left"/>.</summary>
    /// <param name="left">The left table.</param>
    /// <param name="right">The right table.</param>
    /// <param name="keys">The left and right key column indexes, or <see langword="null"/> for a sequential join on row number.</param>
    /// <param name="inner">Leave out left rows without a match (<c>inner=True</c>).</param>
    /// <param name="fullOuter">Keep right rows without a match and every right column (<c>full_outer=True</c>).</param>
    /// <param name="warnings">Where <c>_fork</c>'s duplicate column warnings go.</param>
    /// <returns>The joined table.</returns>
    public static AgateTable Join(AgateTable left, AgateTable right, (int Left, int Right)? keys, bool inner, bool fullOuter, AgateWarnings warnings)
    {
        int? rightKey = keys?.Right;
        List<object> leftData = KeyData(left, keys?.Left);
        List<object> rightData = KeyData(right, rightKey);
        int? droppedRightColumn = fullOuter ? null : rightKey;
        Dictionary<object, List<IReadOnlyList<object?>>> rightHash = HashRows(right, rightData);

        List<IReadOnlyList<object?>> rows = [];
        for (int leftIndex = 0; leftIndex < leftData.Count; leftIndex++)
        {
            AddLeftRow(rows, left.Rows[leftIndex], rightHash.GetValueOrDefault(leftData[leftIndex]), right.ColumnNames.Count, droppedRightColumn, inner);
        }

        if (fullOuter)
        {
            AddUnmatchedRightRows(rows, left, right, leftData, rightData);
        }

        return AgateTable.Fork(ColumnNames(left, right, droppedRightColumn), [.. left.ColumnTypes, .. right.ColumnTypes.Where((_, i) => i != droppedRightColumn)], rows, warnings);
    }

    /// <summary>Lines 88-120: each row's key, its row number for a sequential join.</summary>
    private static List<object> KeyData(AgateTable table, int? key) =>
        [.. table.Rows.Select((row, index) => key is int column ? PythonEqualityKey.For(row[column]) : index)];

    /// <summary>Lines 122-141: the left names, then the right ones (less a dropped key) with <c>2</c> on a name the left has.</summary>
    private static List<string> ColumnNames(AgateTable left, AgateTable right, int? droppedRightColumn) =>
    [
        .. left.ColumnNames,
        .. right.ColumnNames
            .Where((_, i) => i != droppedRightColumn)
            .Select(name => left.ColumnNames.Contains(name) ? name + "2" : name),
    ];

    /// <summary>Lines 146-152: the right rows by key.</summary>
    private static Dictionary<object, List<IReadOnlyList<object?>>> HashRows(AgateTable right, List<object> rightData)
    {
        Dictionary<object, List<IReadOnlyList<object?>>> rightHash = [];
        for (int i = 0; i < rightData.Count; i++)
        {
            if (!rightHash.TryGetValue(rightData[i], out List<IReadOnlyList<object?>>? matches))
            {
                rightHash[rightData[i]] = matches = [];
            }

            matches.Add(right.Rows[i]);
        }

        return rightHash;
    }

    /// <summary>Lines 162-197: one row per right-hand match, or (unless inner) the left row padded with None.</summary>
    private static void AddLeftRow(List<IReadOnlyList<object?>> rows, IReadOnlyList<object?> leftRow, List<IReadOnlyList<object?>>? matches, int rightWidth, int? droppedRightColumn, bool inner)
    {
        if (matches is not null)
        {
            foreach (IReadOnlyList<object?> rightRow in matches)
            {
                rows.Add([.. leftRow, .. rightRow.Where((_, k) => k != droppedRightColumn)]);
            }
        }
        else if (!inner)
        {
            rows.Add([.. leftRow, .. Enumerable.Range(0, rightWidth).Where(k => k != droppedRightColumn).Select(_ => (object?)null)]);
        }
    }

    /// <summary>Lines 199-209: each right row whose key no left row has, after None for every left column.</summary>
    private static void AddUnmatchedRightRows(List<IReadOnlyList<object?>> rows, AgateTable left, AgateTable right, List<object> leftData, List<object> rightData)
    {
        HashSet<object> leftSet = [.. leftData];
        for (int rightIndex = 0; rightIndex < rightData.Count; rightIndex++)
        {
            if (!leftSet.Contains(rightData[rightIndex]))
            {
                rows.Add([.. Enumerable.Repeat<object?>(null, left.ColumnNames.Count), .. right.Rows[rightIndex]]);
            }
        }
    }
}
