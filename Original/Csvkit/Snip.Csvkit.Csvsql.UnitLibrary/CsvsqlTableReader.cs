using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Arguments.Common;

namespace Snip.Csvkit.Csvsql;

/// <summary>
/// csvsql's <c>agate.Table.from_csv(f, skip_lines=..., sniff_limit=..., column_types=self.get_column_types(),
/// **self.reader_kwargs)</c> (csvsql.py lines 191-200), read as the other tools read their tables (ADR-0151).
/// </summary>
/// <param name="options">The options.</param>
/// <param name="readerArguments">The reader's keyword arguments (<c>self.reader_kwargs</c>).</param>
/// <param name="skipLines">The <c>-K</c> count.</param>
/// <param name="standardError">Where agate's warnings go.</param>
/// <param name="timeProvider">The clock type inference reads today's date from.</param>
public sealed class CsvsqlTableReader(CsvsqlOptions options, CsvReaderArguments readerArguments, BigInteger skipLines, TextWriter standardError, TimeProvider timeProvider)
{
    /// <summary>Reads one input into a table.</summary>
    /// <param name="input">The input.</param>
    /// <returns>The table; it has no rows when the input is empty or holds only a header.</returns>
    /// <exception cref="PythonException">What reading, sniffing or type inference raises.</exception>
    public AgateTable Read(CsvsqlInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        AgateCsvTableOptions tableOptions = readerArguments.ToTableOptions() with { SkipLines = skipLines, SniffLimit = options.SniffLimit };
        AgateTypeTester tester = CsvkitColumnTypes.Get(options.TypeArguments, timeProvider);
        AgateWarnings warnings = new(standardError, readerArguments.Header == false);
        return AgateCsvTableReader.Read(input.File, tableOptions, tester, warnings);
    }
}
