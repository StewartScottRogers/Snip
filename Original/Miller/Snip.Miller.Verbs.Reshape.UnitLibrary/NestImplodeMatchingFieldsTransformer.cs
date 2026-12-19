using System.Text.RegularExpressions;
using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>
/// <c>nest --implode --values --across-fields -r</c>: the fields matching the regex become one, in the
/// first one's place, holding their nonempty values joined, under the <c>-o</c> name (the pattern
/// text by default).
/// </summary>
/// <param name="outputName">The imploded field's name.</param>
/// <param name="fieldRegex">Matches the fields to implode.</param>
/// <param name="fieldSeparator">The nested field separator.</param>
internal sealed class NestImplodeMatchingFieldsTransformer(string outputName, Regex fieldRegex, string fieldSeparator) : IRecordTransformer
{
    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        string[] matching = [.. record.Names.Where(name => fieldRegex.IsMatch(name))];
        if (matching.Length != 0)
        {
            IEnumerable<string> values = matching
                .Select(record.Get)
                .Where(value => value.Kind != MillerValueKind.Empty)
                .Select(RecordText.Of);
            record.Put(matching[0], MillerValue.FromString(string.Join(fieldSeparator, values)));
            foreach (string fieldName in matching.Skip(1))
            {
                record.Remove(fieldName);
            }

            if (matching[0] != outputName)
            {
                record.Rename(matching[0], outputName);
            }
        }

        sink.Emit(record);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }
}
