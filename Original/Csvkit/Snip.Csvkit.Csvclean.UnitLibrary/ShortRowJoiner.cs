using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Csvclean;

/// <summary>
/// <c>--join-short-rows</c>: the <c>join_short_rows</c> branch of <c>RowChecker.checked_rows</c> and
/// <c>join_rows</c> (<c>csvkit/cleanup.py</c> lines 12-28 and 87-112). Consecutive short rows are merged,
/// edge cells joined by the separator, until they make a row as long as the header.
/// </summary>
/// <param name="columnCount">The header's length.</param>
/// <param name="separator">The text that joins the edge cells.</param>
internal sealed class ShortRowJoiner(int columnCount, string separator)
{
    private List<CleanupError> joinableRowErrors = [];

    /// <summary><c>join_rows(rows, separator)</c>: the rows as one, the last cell of each joined to the first of the next.</summary>
    /// <param name="rows">The rows, at least one.</param>
    /// <param name="separator">The text that joins the edge cells.</param>
    /// <returns>The merged row.</returns>
    /// <exception cref="PythonException"><c>IndexError</c> when the first row has no cells and another follows.</exception>
    public static List<object?> JoinRows(IReadOnlyList<IReadOnlyList<object?>> rows, string separator)
    {
        List<object?> fixedRow = [.. rows[0]];
        foreach (IReadOnlyList<object?> nextRow in rows.Skip(1))
        {
            IReadOnlyList<object?> row = nextRow.Count == 0 ? [string.Empty] : nextRow;
            if (fixedRow.Count == 0)
            {
                throw new PythonException("IndexError", "list index out of range");
            }

            fixedRow[^1] = $"{fixedRow[^1]}{separator}{row[0]}";
            fixedRow.AddRange(row.Skip(1));
        }

        return fixedRow;
    }

    /// <summary>Takes the next row: a short row is held, and when the held rows join to the header's length, the joined row replaces it.</summary>
    /// <param name="row">The row as read.</param>
    /// <param name="lengthError">The row's length error.</param>
    /// <param name="removeFixedError">Called with each held row's error once its row is joined.</param>
    /// <returns>The joined row, or <paramref name="row"/>.</returns>
    public IReadOnlyList<object?> Take(IReadOnlyList<object?> row, CleanupError lengthError, Action<CleanupError> removeFixedError)
    {
        if (row.Count >= columnCount)
        {
            joinableRowErrors = [];
            return row;
        }

        joinableRowErrors.Add(lengthError);
        return joinableRowErrors.Count > 1 ? TryJoin(row, removeFixedError) : row;
    }

    private IReadOnlyList<object?> TryJoin(IReadOnlyList<object?> row, Action<CleanupError> removeFixedError)
    {
        while (joinableRowErrors.Count > 0)
        {
            List<object?> fixedRow = JoinRows([.. joinableRowErrors.Select(error => error.Row)], separator);
            if (fixedRow.Count < columnCount)
            {
                break;
            }

            if (fixedRow.Count == columnCount)
            {
                joinableRowErrors.ForEach(removeFixedError);
                joinableRowErrors = [];
                return fixedRow;
            }

            joinableRowErrors = joinableRowErrors[1..];
        }

        return row;
    }
}
