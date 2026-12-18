using System.Globalization;
using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Arguments.Common;

namespace Snip.Csvkit.Csvjson.Table;

/// <summary>
/// agate 1.14.2's <c>Table.from_csv</c> (agate/table/from_csv.py) and <c>Table.__init__</c>
/// (agate/table/__init__.py lines 73-140) as csvjson's <c>read_csv_to_table</c> calls them (csvjson.py lines
/// 114-122): skip <c>-K</c> lines, sniff the dialect, read the header and rows, infer the column types and cast.
/// </summary>
internal static class AgateTableReader
{
    /// <summary>Reads the table.</summary>
    /// <param name="lines">The input's lines, each with its line ending.</param>
    /// <param name="isStandardInput">Whether the input is standard input, which is sniffed through <c>peek</c>.</param>
    /// <param name="skipLines">The <c>-K</c> count.</param>
    /// <param name="sniffLimit">The <c>-y</c> limit, <see langword="null"/> for <c>-1</c> (all); 0 or less sniffs nothing.</param>
    /// <param name="readerArguments">The reader's keyword arguments.</param>
    /// <param name="possibleTypes">The types <c>get_column_types</c> tests, in order.</param>
    /// <param name="warn">Receives each warning agate raises.</param>
    /// <returns>The table.</returns>
    /// <exception cref="PythonException">What the reader raises, or <c>ValueError</c> for a bad header or an over-long row.</exception>
    /// <exception cref="AgateFieldSizeLimitException">A field is longer than the field size limit.</exception>
    public static AgateTable Read(
        IReadOnlyList<string> lines,
        bool isStandardInput,
        BigInteger skipLines,
        BigInteger? sniffLimit,
        CsvReaderArguments readerArguments,
        IReadOnlyList<AgateDataType> possibleTypes,
        Action<AgateWarning> warn)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(readerArguments);
        int skipped = (int)BigInteger.Clamp(skipLines, 0, lines.Count);
        IReadOnlyList<string> rest = [.. lines.Skip(skipped)];
        CsvDialectOptions options = Sniff(string.Concat(lines.Take(skipped)), string.Concat(rest), isStandardInput, sniffLimit, readerArguments.Options, warn);
        bool header = readerArguments.Header ?? true;
        AgateCsvReader reader = new(rest, options, readerArguments.FieldSizeLimit, lineNumbers: false, header: header);
        IReadOnlyList<object?> headerRow = header ? reader.ReadRow() ?? [] : [];
        List<IReadOnlyList<object?>> rows = [];
        while (reader.ReadRow() is IReadOnlyList<object?> row)
        {
            rows.Add(row);
        }

        IReadOnlyList<string> columnNames = headerRow.Count > 0
            ? ColumnNameDeduplicator.Deduplicate(headerRow, warn)
            : LetterNames(rows, header, warn);
        IReadOnlyList<AgateDataType> columnTypes = AgateCellTypes.Infer(rows, columnNames.Count, possibleTypes);
        return new AgateTable(columnNames, columnTypes, CastRows(rows, columnTypes));
    }

    /// <summary>
    /// from_csv.py lines 65-83: the sniffed dialect under the reader's own keyword arguments, or those alone when
    /// sniffing is off or fails (with agate's <c>RuntimeWarning</c>).
    /// </summary>
    private static CsvDialectOptions Sniff(string skipped, string rest, bool isStandardInput, BigInteger? sniffLimit, CsvDialectOptions given, Action<AgateWarning> warn)
    {
        if (sniffLimit is BigInteger limit && limit <= 0)
        {
            return given;
        }

        AgateSniffResult result = AgateSniffer.Sniff(SniffSample.Take(skipped, rest, isStandardInput, sniffLimit));
        if (result.Dialect is not CsvDialectOptions sniffed)
        {
            warn(AgateWarning.SniffingFailed(result.Warning!));
            return given;
        }

        return Merge(given, sniffed);
    }

    private static T? Given<T>(T? given, T? sniffed) => given ?? sniffed;

    /// <summary>The sniffed dialect with each reader option given on the command line put over it (csvkit's <c>reader_kwargs</c>).</summary>
    private static CsvDialectOptions Merge(CsvDialectOptions given, CsvDialectOptions sniffed)
    {
        return new CsvDialectOptions
        {
            Delimiter = Given(given.Delimiter, sniffed.Delimiter),
            DoubleQuote = Given(given.DoubleQuote, sniffed.DoubleQuote),
            EscapeChar = Given(given.EscapeChar, sniffed.EscapeChar),
            LineTerminator = sniffed.LineTerminator,
            QuoteChar = Given(given.QuoteChar, sniffed.QuoteChar),
            Quoting = Given(given.Quoting, sniffed.Quoting),
            SkipInitialSpace = Given(given.SkipInitialSpace, sniffed.SkipInitialSpace),
        };
    }

    /// <summary>
    /// <c>Table.__init__</c> without column names (lines 81-91): none for no rows, else the first row's width of
    /// letter names, with a <c>RuntimeWarning</c> csvkit silences under <c>-H</c> (csvkit/cli.py lines 143-144).
    /// </summary>
    private static IReadOnlyList<string> LetterNames(List<IReadOnlyList<object?>> rows, bool header, Action<AgateWarning> warn)
    {
        if (rows.Count == 0)
        {
            return [];
        }

        IReadOnlyList<string> names = [.. Enumerable.Range(0, rows[0].Count).Select(DefaultHeaders.LetterName)];
        if (header)
        {
            warn(AgateWarning.ColumnNamesNotSpecified(names));
        }

        return names;
    }

    /// <summary>Lines 119-140: each row cast cell by cell and padded with <c>None</c>; a row wider than the table is refused.</summary>
    private static List<object?[]> CastRows(List<IReadOnlyList<object?>> rows, IReadOnlyList<AgateDataType> columnTypes)
    {
        List<object?[]> castRows = new(rows.Count);
        for (int index = 0; index < rows.Count; index++)
        {
            IReadOnlyList<object?> row = rows[index];
            if (row.Count > columnTypes.Count)
            {
                throw new PythonException(
                    "ValueError",
                    string.Create(CultureInfo.InvariantCulture, $"Row {index} has {row.Count} values, but Table only has {columnTypes.Count} columns."));
            }

            castRows.Add([.. columnTypes.Select((columnType, column) => AgateCellTypes.Cast(columnType, column < row.Count ? row[column] : null))]);
        }

        return castRows;
    }
}
