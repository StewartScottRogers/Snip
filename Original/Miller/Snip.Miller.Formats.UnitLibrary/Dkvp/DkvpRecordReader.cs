using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Dkvp;

/// <summary>Reads DKVP: each field is a name, the pair separator and a value; a field with no pair separator is named by its position from 1; empty fields are skipped; an empty line is an empty record.</summary>
public sealed class DkvpRecordReader : IRecordReader
{
    private readonly ReaderSettings settings;
    private readonly LineRecordReader lines;

    /// <summary>Initializes a new instance of the <see cref="DkvpRecordReader"/> class.</summary>
    /// <param name="options">The reader options.</param>
    /// <exception cref="MillerFormatException">A separator regular expression does not parse.</exception>
    public DkvpRecordReader(RecordReaderOptions options)
    {
        this.settings = ReaderSettings.Resolve(options, DkvpFormat.Separators);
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
            string field = fields[index];
            if (field.Length == 0)
            {
                continue;
            }

            bool paired = this.settings.Pairs.TrySplitPair(field, out string name, out string value);
            this.settings.PutField(record, paired ? name : ReaderSettings.PositionalName(index), this.settings.InferValue(paired ? value : field));
        }

        return record;
    }
}
