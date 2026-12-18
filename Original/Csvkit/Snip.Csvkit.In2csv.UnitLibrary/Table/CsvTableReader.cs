using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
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
        AgateCsvTableOptions options = readerArguments.ToTableOptions() with { SniffLimit = sniffLimit == BigInteger.MinusOne ? null : sniffLimit };
        return AgateCsvTableReader.Read(AgateCsvInput.FromLines([.. lines], isStandardInput: false), options, new AgateTypeTester(types: possibleTypes), warnings);
    }
}
