using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Nidx;

/// <summary>Reads NIDX: each field, empty ones included, is a value named by its position from 1; an empty line is an empty record.</summary>
public sealed class NidxRecordReader : IRecordReader
{
    private readonly ReaderSettings settings;
    private readonly LineRecordReader lines;

    /// <summary>Initializes a new instance of the <see cref="NidxRecordReader"/> class.</summary>
    /// <param name="options">The reader options.</param>
    /// <exception cref="MillerFormatException">A separator regular expression does not parse.</exception>
    public NidxRecordReader(RecordReaderOptions options)
    {
        this.settings = ReaderSettings.Resolve(options, NidxFormat.Separators);
        this.lines = new LineRecordReader(this.settings, this.ParseLine);
    }

    /// <inheritdoc/>
    public IEnumerable<MillerMap> ReadRecords(TextReader input, TextWriter commentOutput) => this.lines.ReadRecords(input, commentOutput);

    private MillerMap ParseLine(string line)
    {
        MillerMap record = new();
        if (line.Length == 0)
        {
            return record;
        }

        List<string> fields = this.settings.Fields.Split(line);
        for (int index = 0; index < fields.Count; index++)
        {
            record.Put(ReaderSettings.PositionalName(index), this.settings.InferValue(fields[index]));
        }

        return record;
    }
}
