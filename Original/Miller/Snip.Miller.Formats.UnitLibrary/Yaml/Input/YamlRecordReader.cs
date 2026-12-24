using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.TopLevelLists;
using Snip.Miller.Records;
using Snip.Miller.Yaml;
using Snip.Miller.Yaml.Nodes;

namespace Snip.Miller.Formats.Yaml.Input;

/// <summary>
/// Reads YAML as mlr 6.24.0 does: each document is a record or a list of records. Records are held back until a batch
/// is full, because mlr loses the batch in hand when it meets an error. The comment and separator options do not apply.
/// </summary>
/// <param name="recordsPerBatch">How many records are a batch (<c>--records-per-batch</c>).</param>
public sealed class YamlRecordReader(long recordsPerBatch) : IListReadingRecordReader
{
    /// <inheritdoc/>
    public bool HasReadList { get; private set; }

    /// <inheritdoc/>
    /// <remarks>Reads the bytes behind <paramref name="input"/> when it is a UTF-8 <see cref="StreamReader"/>, of which nothing may have been read. Passes no comments.</remarks>
    public IEnumerable<MillerMap> ReadRecords(TextReader input, TextWriter commentOutput)
    {
        ArgumentNullException.ThrowIfNull(input);
        return this.ReadBatches(input).SelectMany(batch => batch);
    }

    private static MillerMap RecordOf(MillerValue value) => value.Kind == MillerValueKind.Map
        ? value.MapValue
        : throw new MillerFormatException("mlr: valid but unmillerable YAML: expected map (object); got " + value.TypeName);

    private static IEnumerable<MillerValue> ReadDocuments(TextReader input)
    {
        YamlAliasLimit limit = new();
        YamlNodeDecoder decoder = new(limit);
        YamlRecordValueBuilder builder = new(limit);
        YamlDocumentReader documents = new(YamlInputBytes.Of(input));
        while (ReadDocument(documents, decoder, builder) is { } document)
        {
            yield return document;
        }
    }

    private static MillerValue? ReadDocument(YamlDocumentReader documents, YamlNodeDecoder decoder, YamlRecordValueBuilder builder)
    {
        try
        {
            return documents.ReadDocument() is { } node ? builder.Build(decoder.Decode(node), node) : null;
        }
        catch (YamlException exception)
        {
            throw new MillerFormatException("mlr: " + exception.Message, exception);
        }
        catch (IOException exception)
        {
            throw new MillerFormatException("mlr: yaml: input error: " + exception.Message, exception);
        }
    }

    private IEnumerable<List<MillerMap>> ReadBatches(TextReader input)
    {
        List<MillerMap> batch = [];
        foreach (MillerValue document in ReadDocuments(input))
        {
            this.HasReadList |= document.Kind == MillerValueKind.Array;
            foreach (MillerValue value in document.Kind == MillerValueKind.Array ? document.ArrayValue : [document])
            {
                batch.Add(RecordOf(value));
                if (batch.Count >= recordsPerBatch)
                {
                    yield return batch;
                    batch = [];
                }
            }
        }

        yield return batch;
    }
}
