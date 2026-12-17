using System.Globalization;

namespace Snip.Csvkit.Agate.Csv;

/// <summary>
/// agate 1.14.2's <c>agate.csv.Reader</c> (<c>agate/csv_py3.py</c>): CPython's reader, with an optional
/// line number column put first and a field over the limit reported as
/// <see cref="AgateFieldSizeLimitException"/>.
/// </summary>
public sealed class AgateCsvReader
{
    private readonly CsvReader reader;
    private readonly long fieldSizeLimit;

    /// <summary>Creates a reader, as <c>agate.csv.reader(f, field_size_limit, line_numbers, header, **kwargs)</c> does.</summary>
    /// <param name="lines">The input lines, each with its line ending (<see cref="PythonTextLines.SplitKeepingLineEnds"/>).</param>
    /// <param name="options">The dialect keyword arguments.</param>
    /// <param name="fieldSizeLimit">The field size limit; <see langword="null"/> or 0 keeps CPython's default.</param>
    /// <param name="lineNumbers">Whether to put a line number column first.</param>
    /// <param name="header">Whether the first record is a header, named <c>line_numbers</c> in that column.</param>
    public AgateCsvReader(IEnumerable<string> lines, CsvDialectOptions options, long? fieldSizeLimit = null, bool lineNumbers = false, bool header = true)
    {
        this.fieldSizeLimit = fieldSizeLimit is null or 0 ? CsvReader.DefaultFieldSizeLimit : fieldSizeLimit.Value;
        reader = new CsvReader(lines, CsvDialect.Create(options), this.fieldSizeLimit);
        LineNumbers = lineNumbers;
        Header = header;
    }

    /// <summary>Gets a value indicating whether a line number column is put first.</summary>
    public bool LineNumbers { get; }

    /// <summary>Gets a value indicating whether the first record is a header.</summary>
    public bool Header { get; }

    /// <summary>Gets the dialect.</summary>
    public CsvDialect Dialect => reader.Dialect;

    /// <summary>Gets the number of lines read so far.</summary>
    public long LineNumber => reader.LineNumber;

    /// <summary>Reads the next record.</summary>
    /// <returns>The fields, or <see langword="null"/> at the end of the input.</returns>
    /// <exception cref="AgateFieldSizeLimitException">A field is longer than the field size limit.</exception>
    /// <exception cref="CsvException">Any other error CPython's reader raises.</exception>
    public IReadOnlyList<object?>? ReadRow()
    {
        IReadOnlyList<object?>? row;
        try
        {
            row = reader.ReadRow();
        }
        catch (CsvException error) when (error.Message.Contains("field larger than field limit", StringComparison.Ordinal))
        {
            throw new AgateFieldSizeLimitException(fieldSizeLimit, reader.LineNumber);
        }

        if (row is null || !LineNumbers)
        {
            return row;
        }

        List<object?> numbered = [.. row];
        numbered.Insert(0, Header && LineNumber == 1
            ? "line_numbers"
            : (Header ? LineNumber - 1 : LineNumber).ToString(CultureInfo.InvariantCulture));
        return numbered;
    }
}
