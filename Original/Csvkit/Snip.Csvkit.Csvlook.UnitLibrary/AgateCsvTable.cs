using System.Numerics;
using System.Text;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Csvlook;

/// <summary>
/// agate 1.14.2's <c>Table.from_csv</c> (<c>agate/table/from_csv.py</c> lines 7-107) over csvkit's input file:
/// skip <c>-K</c> lines, sniff the dialect from a sample, read the header and at most <c>row_limit</c> rows, and
/// build the <see cref="AgateTable"/>.
/// </summary>
internal static class AgateCsvTable
{
    /// <summary>CPython 3.14's <c>TextIOWrapper._CHUNK_SIZE</c>: the bytes a <c>readline</c> takes from the buffer at a time.</summary>
    internal const int TextChunkSize = 8192;

    /// <summary>Reads the table.</summary>
    /// <param name="lines">Every line of the input, each with its line ending.</param>
    /// <param name="isStandardInput">Whether the input is standard input (<c>f == sys.stdin</c>, line 70).</param>
    /// <param name="options">The arguments csvlook passes.</param>
    /// <param name="warn">Receives each warning.</param>
    /// <param name="warnColumnNames">Whether the <c>Column names not specified</c> warning is shown.</param>
    /// <returns>The table.</returns>
    /// <exception cref="PythonException">What the reader or the table raises, or <c>ValueError</c> for a <c>row_limit</c> <c>islice</c> refuses.</exception>
    public static AgateTable Read(IReadOnlyList<string> lines, bool isStandardInput, AgateCsvTableOptions options, Action<PythonWarning> warn, bool warnColumnNames)
    {
        int skipped = (int)BigInteger.Clamp(options.SkipLines, 0, lines.Count);
        IReadOnlyList<string> remaining = [.. lines.Skip(skipped)];
        string? sample = Sample(lines, remaining, isStandardInput, options);
        CsvDialectOptions dialect = options.ReaderArguments.Options;
        if (sample is not null)
        {
            dialect = Merge(Sniff(sample, warn), dialect);
        }

        AgateCsvReader reader = (options.ReaderArguments with { Options = dialect }).CreateReader(remaining, options.LineNumbers);
        IReadOnlyList<object?>? columnNames = null;
        if (reader.Header)
        {
            columnNames = reader.ReadRow() ?? [];
        }

        IEnumerable<IReadOnlyList<object?>> rows = Rows(reader);
        if (options.RowLimit is BigInteger rowLimit)
        {
            rows = rows.Take(IsliceStop(rowLimit));
        }

        return AgateTable.Create(rows, columnNames, options.TypeTester, warn, warnColumnNames);
    }

    /// <summary>
    /// Lines 64-80: the whole rest of the input when <c>sniff_limit</c> is None; nothing to sniff when it is 0 or
    /// less; otherwise its first characters. Standard input is peeked at as bytes: after a <c>-K</c> readline the
    /// text wrapper has already taken whole 8,192-byte chunks, so the peek starts after them (ADR-0140).
    /// </summary>
    private static string? Sample(IReadOnlyList<string> lines, IReadOnlyList<string> remaining, bool isStandardInput, AgateCsvTableOptions options)
    {
        if (options.SniffLimit is not BigInteger limit)
        {
            return string.Concat(remaining);
        }

        if (limit <= 0)
        {
            return null;
        }

        long stop = (long)BigInteger.Min(limit, long.MaxValue);
        string text = isStandardInput && options.SkipLines > 0
            ? AfterTakenChunks(string.Concat(lines), Encoding.UTF8.GetByteCount(string.Concat(lines.Take((int)BigInteger.Min(options.SkipLines, lines.Count)))))
            : string.Concat(remaining);
        return PythonCodePointText.Prefix(text, stop);
    }

    /// <summary>The text after the chunks the skipped lines' <c>readline</c> calls took, a character cut by the chunk edge dropped (<c>decode(..., 'ignore')</c>).</summary>
    private static string AfterTakenChunks(string text, int skippedBytes)
    {
        int taken = Math.Max(1, (skippedBytes + TextChunkSize - 1) / TextChunkSize) * TextChunkSize;
        int bytes = 0;
        int index = 0;
        while (index < text.Length && bytes < taken)
        {
            int size = char.IsSurrogatePair(text, index) ? 2 : 1;
            bytes += Encoding.UTF8.GetByteCount(text.AsSpan(index, size));
            index += size;
        }

        return text[index..];
    }

    /// <summary>agate's <c>Sniffer.sniff</c>: the dialect, or a <c>RuntimeWarning</c> (from line 83) and no dialect.</summary>
    private static CsvDialectOptions? Sniff(string sample, Action<PythonWarning> warn)
    {
        AgateSniffResult result = AgateSniffer.Sniff(sample);
        if (result.Warning is not null)
        {
            warn(new PythonWarning("agate/table/from_csv.py", 83, "RuntimeWarning", result.Warning, "kwargs['dialect'] = csv.Sniffer().sniff(sample)"));
        }

        return result.Dialect;
    }

    /// <summary>
    /// <c>csv.reader(f, dialect=sniffed, **kwargs)</c>: each keyword argument given overrides the sniffed dialect's
    /// attribute. csvkit always gives <c>doublequote</c> (<c>-b</c> is <c>store_false</c>) and <c>skipinitialspace</c>
    /// (<c>-S</c> is <c>store_true</c>), so the sniffed ones never count; the line terminator is the writer's only.
    /// </summary>
    private static CsvDialectOptions Merge(CsvDialectOptions? sniffed, CsvDialectOptions given) => sniffed is null
        ? given
        : given with
        {
            Delimiter = given.Delimiter ?? sniffed.Delimiter,
            QuoteChar = given.QuoteChar ?? sniffed.QuoteChar,
            Quoting = given.Quoting ?? sniffed.Quoting,
        };

    /// <summary><c>itertools.islice(reader, row_limit)</c>'s stop: from 0 to <c>sys.maxsize</c>, else <c>ValueError</c>.</summary>
    private static int IsliceStop(BigInteger rowLimit) =>
        rowLimit < 0 || rowLimit > long.MaxValue
            ? throw new PythonException("ValueError", "Stop argument for islice() must be None or an integer: 0 <= x <= sys.maxsize.")
            : (int)BigInteger.Min(rowLimit, int.MaxValue);

    private static IEnumerable<IReadOnlyList<object?>> Rows(AgateCsvReader reader)
    {
        while (reader.ReadRow() is IReadOnlyList<object?> row)
        {
            yield return row;
        }
    }
}
