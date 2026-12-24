using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.TopLevelLists;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Json;

/// <summary>
/// Reads JSON as mlr 6.24.0 does: any run of top-level objects and arrays of objects, each object a record; a
/// string stays a string, a number is inferred from its text, a repeated key keeps its last value, and any other
/// top-level value is <c>mlr: valid but unmillerable JSON</c>.
/// </summary>
public sealed class JsonRecordReader : IListReadingRecordReader
{
    private readonly RecordReaderOptions options;
    private readonly JsonListInput listInput;

    /// <summary>Initializes a new instance of the <see cref="JsonRecordReader"/> class.</summary>
    /// <param name="options">The reader options; only the comment handling and prefix, and how a number becomes a value, apply to JSON.</param>
    /// <param name="listInput">Marked when the input holds a top-level array, for the JSON writer.</param>
    public JsonRecordReader(RecordReaderOptions options, JsonListInput listInput)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(listInput);
        this.options = options;
        this.listInput = listInput;
    }

    /// <inheritdoc/>
    public bool HasReadList { get; private set; }

    /// <inheritdoc/>
    public IEnumerable<MillerMap> ReadRecords(TextReader input, TextWriter commentOutput)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(commentOutput);
        TextReader text = this.options.Comments switch
        {
            CommentHandling.None => input,
            CommentHandling.Skip => new JsonCommentFilter(input, this.options.CommentPrefix, null),
            _ => new JsonCommentFilter(input, this.options.CommentPrefix, commentOutput),
        };
        return this.ReadTopLevel(new JsonValueParser(text, this.options.InferType));
    }

    private static MillerMap RecordOf(MillerValue value) => value.Kind == MillerValueKind.Map
        ? value.MapValue
        : throw new MillerFormatException("mlr: valid but unmillerable JSON. Expected map (JSON object); got " + value.TypeName);

    private IEnumerable<MillerMap> ReadTopLevel(JsonValueParser parser)
    {
        while (parser.SkipWhitespace() != -1)
        {
            MillerValue value = parser.ParseValue();
            if (value.Kind != MillerValueKind.Array)
            {
                yield return RecordOf(value);
                continue;
            }

            this.HasReadList = true;
            this.listInput.MarkSeen();
            foreach (MillerValue element in value.ArrayValue)
            {
                yield return RecordOf(element);
            }
        }
    }
}
