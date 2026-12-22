using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Pprint;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Box;

/// <summary>Writes Miller's box format: barred PPRINT drawn with Unicode box characters, with a rule after every row and each <c>│</c> in a value written as <c>\│</c>. Without headers the top rule is still drawn.</summary>
public sealed class BoxRecordWriter : IRecordWriter
{
    private readonly PprintRecordWriter tables;

    /// <summary>Initializes a new instance of the <see cref="BoxRecordWriter"/> class.</summary>
    /// <param name="options">The writer options.</param>
    /// <param name="pprintOptions">The PPRINT options, of which box output takes the alignment and headerless ones; it is always drawn with box characters.</param>
    public BoxRecordWriter(RecordWriterOptions options, PprintWriterOptions pprintOptions)
    {
        ArgumentNullException.ThrowIfNull(pprintOptions);
        this.tables = new PprintRecordWriter(options, pprintOptions with { BarredUnicode = true, Boxed = true });
    }

    /// <inheritdoc/>
    public void WriteRecord(MillerMap record, TextWriter output) => this.tables.WriteRecord(record, output);

    /// <inheritdoc/>
    public void EndOfStream(TextWriter output) => this.tables.EndOfStream(output);
}
