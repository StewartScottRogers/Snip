using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Basic;

/// <summary><c>rename</c>'s record transformer for plain names: each field whose name is an old name takes the new one.</summary>
/// <param name="pairs">The old and new names.</param>
internal sealed class RenameTransformer(IReadOnlyList<KeyValuePair<string, string>> pairs) : IRecordTransformer
{
    private readonly Dictionary<string, string> newNames = pairs.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        foreach (string name in record.Names.ToList())
        {
            if (this.newNames.TryGetValue(name, out string? newName))
            {
                record.Rename(name, newName);
            }
        }

        sink.Emit(record);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }
}
