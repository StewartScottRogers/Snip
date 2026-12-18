using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Inference;

namespace Snip.Csvkit.Agate.Table;

/// <summary>
/// agate 1.14.2's <c>Table.from_csv</c> (<c>agate/table/from_csv.py</c> lines 7-107): <c>skip_lines</c> lines
/// skipped, the dialect sniffed from a sample unless <c>sniff_limit</c> is zero or less, the explicit reader options
/// laid over the sniffed dialect, the header row read when <c>header</c>, at most <c>row_limit</c> rows, and the
/// table built with the type tester.
/// </summary>
public static class AgateCsvTableReader
{
    /// <summary>Reads <paramref name="input"/> into a table.</summary>
    /// <param name="input">The opened input.</param>
    /// <param name="options">The keyword arguments.</param>
    /// <param name="tester">The type tester (<c>column_types</c>).</param>
    /// <param name="warnings">Where agate's warnings go.</param>
    /// <returns>The table.</returns>
    /// <exception cref="PythonException">What reading, sniffing or the table raises.</exception>
    public static AgateTable Read(AgateCsvInput input, AgateCsvTableOptions options, AgateTypeTester tester, AgateWarnings warnings)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(options);
        input.SkipLines(options.SkipLines);
        (IEnumerable<string> lines, CsvDialectOptions dialect) = SniffedLines(input, options, warnings);
        AgateCsvReader reader = new(lines, dialect, options.FieldSizeLimit, options.LineNumbers, options.Header);
        IReadOnlyList<object?>? columnNames = options.Header ? reader.ReadRow() ?? [] : null;
        IEnumerable<IReadOnlyList<object?>> rows = ReadRows(reader);
        if (options.RowLimit is BigInteger rowLimit)
        {
            rows = rows.Take(IsliceStop(rowLimit));
        }

        return AgateTable.Create([.. rows], columnNames, tester, warnings, AgateWarningSite.FromCsvTable);
    }

    /// <summary>
    /// <c>csv.reader(f, dialect=sniffed, **kwargs)</c>: each keyword argument given overrides the sniffed dialect's
    /// attribute; with no sniffed dialect (None), the given ones stand alone.
    /// </summary>
    /// <param name="given">The keyword arguments.</param>
    /// <param name="sniffed">The sniffed dialect, or <see langword="null"/>.</param>
    /// <returns>The reader's dialect.</returns>
    public static CsvDialectOptions Merge(CsvDialectOptions given, CsvDialectOptions? sniffed)
    {
        ArgumentNullException.ThrowIfNull(given);
        return sniffed is null ? given : MergeQuoting(given, sniffed) with
        {
            Delimiter = given.Delimiter ?? sniffed.Delimiter,
            EscapeChar = given.EscapeChar ?? sniffed.EscapeChar,
            LineTerminator = given.LineTerminator ?? sniffed.LineTerminator,
            SkipInitialSpace = given.SkipInitialSpace ?? sniffed.SkipInitialSpace,
        };
    }

    /// <summary>
    /// Lines 63-85: the lines the reader reads and its dialect. <c>sniff_limit=None</c> reads the rest of the input
    /// as the sample; a positive limit samples without moving; zero or less does not sniff.
    /// </summary>
    private static (IEnumerable<string> Lines, CsvDialectOptions Dialect) SniffedLines(AgateCsvInput input, AgateCsvTableOptions options, AgateWarnings warnings)
    {
        if (options.SniffLimit is not BigInteger limit)
        {
            List<string> rest = [.. input.RemainingLines()];
            return (rest, Merge(options.Dialect, Sniff(string.Concat(rest), warnings)));
        }

        if (limit.Sign <= 0)
        {
            return (input.RemainingLines(), options.Dialect);
        }

        string sample = input.Sample(limit);
        return (input.RemainingLines(), Merge(options.Dialect, Sniff(sample, warnings)));
    }

    /// <summary>Lines 82-83: agate's <c>Sniffer().sniff(sample)</c>, its <c>RuntimeWarning</c> written when sniffing fails.</summary>
    private static CsvDialectOptions? Sniff(string sample, AgateWarnings warnings)
    {
        AgateSniffResult sniffed = AgateSniffer.Sniff(sample);
        if (sniffed.Warning is not null)
        {
            warnings.Warn(AgateWarningSite.FromCsvSniff, "RuntimeWarning", sniffed.Warning);
        }

        return sniffed.Dialect;
    }

    private static CsvDialectOptions MergeQuoting(CsvDialectOptions given, CsvDialectOptions sniffed) => given with
    {
        DoubleQuote = given.DoubleQuote ?? sniffed.DoubleQuote,
        QuoteChar = given.QuoteChar ?? sniffed.QuoteChar,
        Quoting = given.Quoting ?? sniffed.Quoting,
        Strict = given.Strict ?? sniffed.Strict,
    };

    /// <summary><c>itertools.islice(reader, row_limit)</c>'s stop: from 0 to <c>sys.maxsize</c>, else <c>ValueError</c>.</summary>
    private static int IsliceStop(BigInteger rowLimit) =>
        rowLimit < 0 || rowLimit > long.MaxValue
            ? throw new PythonException("ValueError", "Stop argument for islice() must be None or an integer: 0 <= x <= sys.maxsize.")
            : (int)BigInteger.Min(rowLimit, int.MaxValue);

    private static IEnumerable<IReadOnlyList<object?>> ReadRows(AgateCsvReader reader)
    {
        while (reader.ReadRow() is IReadOnlyList<object?> row)
        {
            yield return row;
        }
    }
}
