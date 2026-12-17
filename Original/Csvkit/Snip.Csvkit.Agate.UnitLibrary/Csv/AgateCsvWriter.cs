namespace Snip.Csvkit.Agate.Csv;

/// <summary>
/// agate 1.14.2's <c>agate.csv.Writer</c> (<c>agate/csv_py3.py</c>): CPython's writer with a line
/// terminator of <c>\n</c> unless one is given, an optional <c>line_number</c> column first, and each
/// <c>\r</c> in a string field written as <c>\n</c>.
/// </summary>
public sealed class AgateCsvWriter
{
    private readonly CsvWriter writer;
    private int rowCount;

    /// <summary>Creates a writer, as <c>agate.csv.writer(f, line_numbers, **kwargs)</c> does.</summary>
    /// <param name="output">Where the records go.</param>
    /// <param name="options">The dialect keyword arguments; a missing line terminator becomes <c>\n</c>.</param>
    /// <param name="lineNumbers">Whether to put a line number column first.</param>
    public AgateCsvWriter(TextWriter output, CsvDialectOptions options, bool lineNumbers = false)
    {
        ArgumentNullException.ThrowIfNull(options);
        writer = new CsvWriter(output, CsvDialect.Create(options with { LineTerminator = options.LineTerminator ?? "\n" }));
        LineNumbers = lineNumbers;
    }

    /// <summary>Gets a value indicating whether a line number column is put first.</summary>
    public bool LineNumbers { get; }

    /// <summary>Gets the dialect.</summary>
    public CsvDialect Dialect => writer.Dialect;

    /// <summary>Writes one record: <c>line_number</c> then 1, 2, … first when numbering lines.</summary>
    /// <param name="row">The fields.</param>
    /// <exception cref="CsvException">The <c>_csv.Error</c> CPython raises for a field it cannot write.</exception>
    public void WriteRow(IEnumerable<object?> row)
    {
        List<object?> fields = [.. row];
        if (LineNumbers)
        {
            fields.Insert(0, rowCount == 0 ? "line_number" : rowCount);
            rowCount++;
        }

        writer.WriteRow(fields.Select(field => field is string text ? text.Replace('\r', '\n') : field));
    }

    /// <summary>Writes each record in turn.</summary>
    /// <param name="rows">The records.</param>
    public void WriteRows(IEnumerable<IEnumerable<object?>> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        foreach (IEnumerable<object?> row in rows)
        {
            WriteRow(row);
        }
    }
}
