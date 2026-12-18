using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Arguments.Common;

namespace Snip.Csvkit.Csvsort;

/// <summary>agate 1.14.2's <c>Table.from_csv</c> (<c>agate/table/from_csv.py</c> lines 7-107), as csvsort calls it (csvsort.py lines 53-60).</summary>
internal static class AgateCsvTable
{
    /// <summary>Reads the table: skips <paramref name="skipLines"/> lines, sniffs the dialect, reads the header and the rows.</summary>
    /// <param name="lines">The input lines, each with its line ending.</param>
    /// <param name="isStandardInput">Whether the input is standard input (<c>f == sys.stdin</c>).</param>
    /// <param name="skipLines">The <c>-K</c> count.</param>
    /// <param name="sniffLimit">The sniff limit; <see langword="null"/> sniffs everything, zero or less nothing.</param>
    /// <param name="readerArguments">csvkit's reader keyword arguments, <c>header</c> among them.</param>
    /// <param name="tester">The type tester.</param>
    /// <param name="warn">Receives each warning's text.</param>
    /// <returns>The table.</returns>
    public static AgateTable Read(
        IReadOnlyList<string> lines,
        bool isStandardInput,
        BigInteger skipLines,
        BigInteger? sniffLimit,
        CsvReaderArguments readerArguments,
        AgateTypeTester tester,
        Action<string> warn)
    {
        int skipped = skipLines > 0 ? (int)BigInteger.Min(skipLines, lines.Count) : 0;
        CsvDialectOptions options = sniffLimit is not BigInteger limit || limit > 0
            ? Merge(readerArguments.Options, Sniff(AgateSniffSample.Take(lines, skipped, isStandardInput, sniffLimit), warn))
            : readerArguments.Options;
        bool header = readerArguments.Header ?? true;
        AgateCsvReader reader = (readerArguments with { Options = options }).CreateReader(lines.Skip(skipped));
        IReadOnlyList<object?>? columnNames = header ? ReadHeader(reader) : null;
        return AgateTable.Create(ReadRows(reader), columnNames, tester, warn, ignoreNamesNotSpecified: !header);
    }

    /// <summary>
    /// <c>csv.reader(f, dialect=sniffed, **kwargs)</c>: each keyword argument given overrides the sniffed
    /// dialect's attribute; with no sniffed dialect (<c>None</c>), CPython's defaults stand.
    /// </summary>
    internal static CsvDialectOptions Merge(CsvDialectOptions given, CsvDialectOptions? sniffed) =>
        sniffed is null ? given : MergeQuoting(given, sniffed) with
        {
            Delimiter = given.Delimiter ?? sniffed.Delimiter,
            EscapeChar = given.EscapeChar ?? sniffed.EscapeChar,
            LineTerminator = given.LineTerminator ?? sniffed.LineTerminator,
            SkipInitialSpace = given.SkipInitialSpace ?? sniffed.SkipInitialSpace,
        };

    /// <summary>Lines 82-83: agate's <c>Sniffer().sniff(sample)</c>, its <c>RuntimeWarning</c> written when sniffing fails.</summary>
    private static CsvDialectOptions? Sniff(string sample, Action<string> warn)
    {
        AgateSniffResult sniffed = AgateSniffer.Sniff(sample);
        if (sniffed.Warning is not null)
        {
            warn(PythonWarning.SniffError.Format(sniffed.Warning));
        }

        return sniffed.Dialect;
    }

    /// <summary>Lines 87-92: <c>next(reader)</c>, or <c>[]</c> at the end of the input.</summary>
    private static IReadOnlyList<object?> ReadHeader(AgateCsvReader reader) => reader.ReadRow() ?? [];

    private static List<IReadOnlyList<object?>> ReadRows(AgateCsvReader reader)
    {
        List<IReadOnlyList<object?>> rows = [];
        while (reader.ReadRow() is { } row)
        {
            rows.Add(row);
        }

        return rows;
    }

    private static CsvDialectOptions MergeQuoting(CsvDialectOptions given, CsvDialectOptions sniffed) => given with
    {
        DoubleQuote = given.DoubleQuote ?? sniffed.DoubleQuote,
        QuoteChar = given.QuoteChar ?? sniffed.QuoteChar,
        Quoting = given.Quoting ?? sniffed.Quoting,
        Strict = given.Strict ?? sniffed.Strict,
    };
}
