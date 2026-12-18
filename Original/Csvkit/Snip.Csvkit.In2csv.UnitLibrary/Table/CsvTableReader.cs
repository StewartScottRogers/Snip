using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Arguments.Common;

namespace Snip.Csvkit.In2csv.Table;

/// <summary>
/// agate 1.14.2's <c>Table.from_csv</c> (<c>agate/table/from_csv.py</c> lines 84-104) as in2csv calls it with the
/// reader's arguments, <c>sniff_limit</c> and csvkit's <c>TypeTester</c>; and in2csv's copy of a CSV without
/// inference (<c>in2csv.py</c> lines 143-152).
/// </summary>
internal static class CsvTableReader
{
    /// <summary>
    /// <c>agate.csv.reader(input, **reader_kwargs)</c> written by <c>agate.csv.writer(output, **writer_kwargs)</c>:
    /// in2csv's path for <c>-I</c> with no <c>-H</c>, no <c>-K</c> and <c>--snifflimit 0</c>.
    /// </summary>
    /// <param name="lines">The input's lines.</param>
    /// <param name="readerArguments">The reader's arguments.</param>
    /// <param name="output">Standard output.</param>
    /// <param name="lineNumbers">Whether <c>-l</c> puts a line number column first.</param>
    public static void Copy(IEnumerable<string> lines, CsvReaderArguments readerArguments, TextWriter output, bool lineNumbers)
    {
        AgateCsvReader reader = readerArguments.CreateReader(lines);
        AgateCsvWriter writer = new(output, new CsvDialectOptions(), lineNumbers);
        for (IReadOnlyList<object?>? row = reader.ReadRow(); row is not null; row = reader.ReadRow())
        {
            writer.WriteRow(row);
        }
    }

    /// <summary>
    /// <c>Table.from_csv</c> after its <c>skip_lines</c>: the dialect sniffed from the first <paramref name="sniffLimit"/>
    /// characters (all of them for -1, none for 0 or less), the header row read as the names unless <c>-H</c>, and the
    /// rest as rows.
    /// </summary>
    /// <param name="lines">The input's lines after the skipped ones.</param>
    /// <param name="readerArguments">The reader's arguments; explicit ones override the sniffed dialect's.</param>
    /// <param name="sniffLimit">The <c>-y</c>/<c>--snifflimit</c> value.</param>
    /// <param name="possibleTypes">The <c>TypeTester</c>'s types.</param>
    /// <param name="warnings">Where agate's warnings go.</param>
    /// <returns>The table.</returns>
    public static AgateTable Read(IEnumerable<string> lines, CsvReaderArguments readerArguments, BigInteger sniffLimit, IReadOnlyList<AgateDataType> possibleTypes, AgateWarnings warnings)
    {
        List<string> remaining = [.. lines];
        CsvDialectOptions options = readerArguments.Options;
        if (sniffLimit == BigInteger.MinusOne || sniffLimit.Sign > 0)
        {
            options = SniffedOptions(string.Concat(remaining), sniffLimit, options, warnings);
        }

        bool header = readerArguments.Header ?? true;
        AgateCsvReader reader = new(remaining, options, readerArguments.FieldSizeLimit, lineNumbers: false, header: header);
        IReadOnlyList<object?>? columnNames = header ? reader.ReadRow() ?? [] : null;
        List<IReadOnlyList<object?>> rows = [];
        for (IReadOnlyList<object?>? row = reader.ReadRow(); row is not null; row = reader.ReadRow())
        {
            rows.Add(row);
        }

        return AgateTable.Create(rows, columnNames, possibleTypes, warnings, AgateWarningLocation.FromCsvTable);
    }

    /// <summary>
    /// Lines 66-83: <c>csv.Sniffer().sniff(sample)</c> over the whole text (<c>sniff_limit=None</c>) or its first
    /// characters, with agate's warning when it fails; the reader's explicit arguments then override the dialect.
    /// </summary>
    private static CsvDialectOptions SniffedOptions(string text, BigInteger sniffLimit, CsvDialectOptions explicitOptions, AgateWarnings warnings)
    {
        string sample = sniffLimit.Sign > 0 ? FirstCodePoints(text, sniffLimit) : text;
        AgateSniffResult sniffed = AgateSniffer.Sniff(sample);
        if (sniffed.Warning is not null)
        {
            warnings.Warn(AgateWarningLocation.FromCsvSniff, "RuntimeWarning", sniffed.Warning);
        }

        return Override(sniffed.Dialect ?? new CsvDialectOptions(), explicitOptions);
    }

    /// <summary><c>csv.reader(f, dialect=dialect, **kwargs)</c>: each keyword argument given overrides the dialect's attribute.</summary>
    /// <param name="dialect">The sniffed dialect.</param>
    /// <param name="explicitOptions">The keyword arguments.</param>
    /// <returns>The reader's options.</returns>
    internal static CsvDialectOptions Override(CsvDialectOptions dialect, CsvDialectOptions explicitOptions)
    {
        return explicitOptions with
        {
            Delimiter = explicitOptions.Delimiter ?? dialect.Delimiter,
            QuoteChar = explicitOptions.QuoteChar ?? dialect.QuoteChar,
            DoubleQuote = explicitOptions.DoubleQuote ?? dialect.DoubleQuote,
            SkipInitialSpace = explicitOptions.SkipInitialSpace ?? dialect.SkipInitialSpace,
            Quoting = explicitOptions.Quoting ?? dialect.Quoting,
        };
    }

    /// <summary><c>f.read(n)</c> on a text file: the first <paramref name="count"/> code points.</summary>
    /// <param name="text">The text.</param>
    /// <param name="count">How many code points to take.</param>
    /// <returns>The sample.</returns>
    internal static string FirstCodePoints(string text, BigInteger count)
    {
        int index = 0;
        for (BigInteger taken = 0; index < text.Length && taken < count; taken++)
        {
            index += char.IsSurrogatePair(text, index) ? 2 : 1;
        }

        return text[..index];
    }
}
