using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Recutils;

/// <summary>
/// Reads GNU recutils as mlr 6.24.0 does: each stanza of lines between empty lines is a record, record descriptors
/// (<c>%rec:</c>) included. A line that is not a field loses the rest of its batch of stanzas, as in mlr.
/// </summary>
/// <param name="options">The reader options; the comment handling, type inference, repeated names and size of a batch apply.</param>
/// <param name="arrays">Whether a repeated name's values make an array (<c>--recutils-arrays</c>).</param>
public sealed class RecutilsRecordReader(RecordReaderOptions options, bool arrays) : IRecordReader
{
    private static readonly FormatSeparatorDefaults Separators = new(",", ":", "\n", AllowRepeatFieldSeparator: false);

    private readonly ReaderSettings settings = ReaderSettings.Resolve(options, Separators);

    /// <inheritdoc/>
    public IEnumerable<MillerMap> ReadRecords(TextReader input, TextWriter commentOutput)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(commentOutput);
        return new LineBatches(options).ReadRecords(new RecutilsStanzas(this.settings).Of(input), stanza => this.ReadStanza(stanza, commentOutput));
    }

    private MillerMap? ReadStanza(RecutilsStanza stanza, TextWriter commentOutput)
    {
        foreach (string comment in stanza.CommentLines)
        {
            commentOutput.Write(comment);
            commentOutput.Write('\n');
        }

        if (stanza.DataLines.Count == 0)
        {
            return null;
        }

        IReadOnlyList<(string Name, string Value)> fields = RecutilsFieldLines.Parse(stanza.DataLines);
        return arrays ? this.WithArrays(fields) : this.WithSuffixes(fields);
    }

    private MillerMap WithSuffixes(IReadOnlyList<(string Name, string Value)> fields)
    {
        MillerMap record = new();
        foreach ((string name, string value) in fields)
        {
            this.settings.PutField(record, name, this.settings.InferValue(value));
        }

        return record;
    }

    private MillerMap WithArrays(IReadOnlyList<(string Name, string Value)> fields)
    {
        MillerMap record = new();
        foreach (IGrouping<string, string> field in fields.GroupBy(field => field.Name, field => field.Value, StringComparer.Ordinal))
        {
            List<MillerValue> values = [.. field.Select(this.settings.InferValue)];
            record.Put(field.Key, values.Count == 1 ? values[0] : MillerValue.FromArray(values));
        }

        return record;
    }
}
