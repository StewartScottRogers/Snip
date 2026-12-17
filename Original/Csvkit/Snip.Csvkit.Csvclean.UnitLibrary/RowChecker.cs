using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvclean;

/// <summary>
/// csvkit 2.2.0's <c>RowChecker</c> (<c>csvkit/cleanup.py</c> lines 31-158): reads the header, then yields
/// each row after its fixes while it collects the errors the enabled checks find.
/// </summary>
public sealed class RowChecker
{
    private readonly AgateCsvReader reader;
    private readonly RowCheckerOptions options;
    private readonly List<CleanupError> errors = [];

    /// <summary>Creates a checker and reads the header row, as <c>RowChecker.__init__</c> does.</summary>
    /// <param name="reader">The reader, before its first row.</param>
    /// <param name="options">The checks and fixes.</param>
    public RowChecker(AgateCsvReader reader, RowCheckerOptions options)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(options);
        this.reader = reader;
        this.options = options;
        IReadOnlyList<object?> header = reader.ReadRow() ?? [];
        ColumnNames = options.HeaderNormalizeSpace ? [.. header.Select(name => (object?)PythonStrings.NormalizeSpace((string)name!))] : header;
    }

    /// <summary>Gets the header row (<c>column_names</c>), empty when the input has no rows.</summary>
    public IReadOnlyList<object?> ColumnNames { get; }

    /// <summary>Gets the errors found so far (<c>errors</c>); complete once <see cref="CheckedRows"/> is exhausted.</summary>
    public IReadOnlyList<CleanupError> Errors => errors;

    /// <summary><c>checked_rows</c>: each row ready for standard output.</summary>
    /// <returns>The rows.</returns>
    /// <exception cref="PythonException"><c>ValueError</c> when a joined row's own error is removed before it was reported (<c>--join-short-rows</c> with <c>--length-mismatch</c>), as csvkit does.</exception>
    public IEnumerable<IReadOnlyList<object?>> CheckedRows()
    {
        int columnCount = ColumnNames.Count;
        ShortRowJoiner joiner = new(columnCount, options.Separator);
        long rowCount = 0;
        long[] emptyCounts = new long[columnCount];
        while (reader.ReadRow() is { } readRow)
        {
            rowCount++;
            CleanupError lengthError = new(reader.LineNumber - 1, readRow, $"Expected {columnCount} columns, found {readRow.Count} columns");
            IReadOnlyList<object?> row = Fix(readRow, lengthError, joiner);
            Check(row, lengthError, emptyCounts);
            if (!options.OmitErrorRows || row.Count == columnCount)
            {
                yield return row;
            }
        }

        if (rowCount > 0)
        {
            AddEmptyColumnsError(emptyCounts, rowCount);
        }
    }

    private IReadOnlyList<object?> Fix(IReadOnlyList<object?> row, CleanupError lengthError, ShortRowJoiner joiner)
    {
        if (options.FillShortRows)
        {
            return row.Count < ColumnNames.Count ? [.. row, .. Enumerable.Repeat<object?>(options.FillValue, ColumnNames.Count - row.Count)] : row;
        }

        return options.JoinShortRows ? joiner.Take(row, lengthError, RemoveFixedError) : row;
    }

    private void RemoveFixedError(CleanupError fixedError)
    {
        if (options.LengthMismatch && !errors.Remove(fixedError))
        {
            throw new PythonException("ValueError", "list.remove(x): x not in list");
        }
    }

    private void Check(IReadOnlyList<object?> row, CleanupError lengthError, long[] emptyCounts)
    {
        if (options.LengthMismatch && row.Count != ColumnNames.Count)
        {
            errors.Add(lengthError);
        }

        if (options.EmptyColumns)
        {
            CountEmptyCells(row, emptyCounts);
        }
    }

    private static void CountEmptyCells(IReadOnlyList<object?> row, long[] emptyCounts)
    {
        for (int index = 0; index < emptyCounts.Length; index++)
        {
            if (index >= row.Count || Equals(row[index], string.Empty))
            {
                emptyCounts[index]++;
            }
        }
    }

    private void AddEmptyColumnsError(long[] emptyCounts, long rowCount)
    {
        int[] emptyColumns = [.. Enumerable.Range(0, emptyCounts.Length).Where(index => emptyCounts[index] == rowCount)];
        if (emptyColumns.Length == 0)
        {
            return;
        }

        int offset = options.ZeroBased ? 0 : 1;
        string names = string.Join(", ", emptyColumns.Select(index => PythonStrings.Repr((string)ColumnNames[index]!)));
        string numbers = string.Join(',', emptyColumns.Select(index => index + offset));
        errors.Add(new CleanupError(1, [.. Enumerable.Repeat<object?>(string.Empty, ColumnNames.Count)], $"Empty columns named {names}! Try: csvcut -C {numbers}"));
    }
}
