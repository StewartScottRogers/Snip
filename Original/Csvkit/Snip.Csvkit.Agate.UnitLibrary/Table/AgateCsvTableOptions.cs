using System.Numerics;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.Table;

/// <summary>The keyword arguments a csvkit tool passes to agate 1.14.2's <c>Table.from_csv</c> (<c>agate/table/from_csv.py</c> line 7).</summary>
/// <param name="Dialect">The reader's dialect keyword arguments (<c>**reader_kwargs</c>), laid over the sniffed dialect.</param>
public sealed record AgateCsvTableOptions(CsvDialectOptions Dialect)
{
    /// <summary>Gets <c>skip_lines</c>: <c>-K</c>.</summary>
    public BigInteger SkipLines { get; init; }

    /// <summary>Gets <c>sniff_limit</c>: <see langword="null"/> (None) sniffs everything, zero or less sniffs nothing.</summary>
    public BigInteger? SniffLimit { get; init; }

    /// <summary>Gets <c>row_limit</c>: the most rows read, or <see langword="null"/> for all.</summary>
    public BigInteger? RowLimit { get; init; }

    /// <summary>Gets the reader's <c>field_size_limit</c>, or <see langword="null"/> when not given.</summary>
    public long? FieldSizeLimit { get; init; }

    /// <summary>Gets <c>header</c>: whether the first row holds the column names.</summary>
    public bool Header { get; init; } = true;

    /// <summary>Gets the reader's <c>line_numbers</c>: whether a <c>line_number</c> column comes first.</summary>
    public bool LineNumbers { get; init; }
}
