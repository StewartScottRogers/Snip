using System.Numerics;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Arguments.Common;

namespace Snip.Csvkit.Csvlook;

/// <summary>The arguments csvlook passes to <c>agate.Table.from_csv</c> (csvlook.py lines 50-58).</summary>
/// <param name="SkipLines"><c>skip_lines</c>: <c>-K</c>.</param>
/// <param name="SniffLimit"><c>sniff_limit</c>: <c>-y</c>, or <see langword="null"/> (None) for <c>-1</c>, sniffing everything.</param>
/// <param name="RowLimit"><c>row_limit</c>: <c>--max-rows</c>, or <see langword="null"/>.</param>
/// <param name="TypeTester"><c>column_types</c>: <c>get_column_types()</c>.</param>
/// <param name="LineNumbers"><c>line_numbers</c>: <c>-l</c>.</param>
/// <param name="ReaderArguments"><c>**self.reader_kwargs</c>, with <c>header=False</c> after <c>-H</c>.</param>
internal sealed record AgateCsvTableOptions(
    BigInteger SkipLines,
    BigInteger? SniffLimit,
    BigInteger? RowLimit,
    AgateTypeTester TypeTester,
    bool LineNumbers,
    CsvReaderArguments ReaderArguments);
