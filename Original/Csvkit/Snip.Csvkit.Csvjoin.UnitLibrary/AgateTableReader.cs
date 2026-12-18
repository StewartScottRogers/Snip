using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvjoin;

/// <summary>
/// agate 1.14.2's <c>Table.from_csv</c> (<c>agate/table/from_csv.py</c>) as csvjoin calls it (csvjoin.py lines
/// 75-81): <c>-K</c> lines skipped, the dialect sniffed from a sample unless <c>-y 0</c>, the explicit reader
/// options laid over the sniffed dialect, the header row read unless <c>-H</c>, and the rest made a table.
/// </summary>
/// <param name="readerArguments">The reader's keyword arguments (<c>self.reader_kwargs</c>).</param>
/// <param name="skipLines">The <c>-K</c> count.</param>
/// <param name="sniffLimit">The sniff limit: <see langword="null"/> sniffs everything, zero or less sniffs nothing.</param>
/// <param name="typeTester">The type tester (<c>get_column_types</c>).</param>
/// <param name="warnings">Where agate's warnings go.</param>
internal sealed class AgateTableReader(CsvReaderArguments readerArguments, BigInteger skipLines, BigInteger? sniffLimit, AgateTypeTester typeTester, PythonWarnings warnings)
{
    /// <summary>Reads <paramref name="input"/> into a table.</summary>
    /// <param name="input">The opened input.</param>
    /// <returns>The table.</returns>
    /// <exception cref="PythonException">What reading, sniffing or the table raises.</exception>
    public AgateTable Read(CsvjoinInput input)
    {
        input.SkipLines(skipLines);
        (IEnumerable<string> lines, CsvDialectOptions options) = SniffedLines(input);
        AgateCsvReader reader = new CsvReaderArguments(options, readerArguments.FieldSizeLimit, readerArguments.Header).CreateReader(lines);
        IReadOnlyList<object?>? columnNames = reader.Header ? reader.ReadRow() ?? [] : null;
        return AgateTable.Create(ReadRows(reader), columnNames, typeTester, warnings);
    }

    /// <summary>
    /// Lines 63-85: the lines the reader reads and its dialect. <c>sniff_limit=None</c> reads the rest of the input
    /// as the sample; a positive limit samples without moving; a sniffing failure warns and leaves no dialect.
    /// </summary>
    private (IEnumerable<string> Lines, CsvDialectOptions Options) SniffedLines(CsvjoinInput input)
    {
        if (sniffLimit is not BigInteger limit)
        {
            string text = input.ReadAll();
            return (CsvkitInputFile.SplitAfterNewlines(text), Sniff(text));
        }

        if (limit.Sign <= 0)
        {
            return (input.RemainingLines(), readerArguments.Options);
        }

        string sample = input.Sample(ToSsizeT(limit));
        return (input.RemainingLines(), Sniff(sample));
    }

    /// <summary><c>kwargs['dialect'] = csv.Sniffer().sniff(sample)</c>, with the explicit keyword arguments winning. csvkit always passes <c>doublequote</c> and <c>skipinitialspace</c> (their <c>store_false</c> and <c>store_true</c> defaults), and the sniffer never finds an escape character.</summary>
    private CsvDialectOptions Sniff(string sample)
    {
        AgateSniffResult result = AgateSniffer.Sniff(sample);
        if (result.Dialect is not CsvDialectOptions dialect)
        {
            warnings.Warn(PythonWarningSite.Sniff, "RuntimeWarning", result.Warning!);
            return readerArguments.Options;
        }

        CsvDialectOptions explicitOptions = readerArguments.Options;
        return dialect with
        {
            Delimiter = explicitOptions.Delimiter ?? dialect.Delimiter,
            QuoteChar = explicitOptions.QuoteChar ?? dialect.QuoteChar,
            Quoting = explicitOptions.Quoting ?? dialect.Quoting,
            DoubleQuote = explicitOptions.DoubleQuote,
            EscapeChar = explicitOptions.EscapeChar,
            SkipInitialSpace = explicitOptions.SkipInitialSpace,
        };
    }

    /// <summary>
    /// The sample length as CPython takes it (<c>Py_ssize_t</c>): past <see cref="long.MaxValue"/> an
    /// <c>OverflowError</c>; otherwise no more characters than a string can hold.
    /// </summary>
    private static int ToSsizeT(BigInteger limit) =>
        limit > long.MaxValue
            ? throw new PythonException("OverflowError", "Python int too large to convert to C ssize_t")
            : (int)BigInteger.Min(limit, int.MaxValue);

    private static IEnumerable<IReadOnlyList<object?>> ReadRows(AgateCsvReader reader)
    {
        while (reader.ReadRow() is IReadOnlyList<object?> row)
        {
            yield return row;
        }
    }
}
