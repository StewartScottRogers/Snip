using System.Text.RegularExpressions;
using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>
/// <c>nest --implode --values --across-fields -f</c>: the fields <c>{name}_1</c>, <c>{name}_2</c> and so on
/// leave the record and their values, joined, become the field <c>{name}</c>. As in mlr 6.24.0 it goes
/// after the field before the first of them that has one, or at the start when none does.
/// </summary>
/// <param name="fieldName">The imploded field's name.</param>
/// <param name="explodedFieldRegex">Matches the exploded fields' names.</param>
/// <param name="fieldSeparator">The nested field separator.</param>
internal sealed class NestImplodeValuesAcrossFieldsTransformer(string fieldName, Regex explodedFieldRegex, string fieldSeparator) : IRecordTransformer
{
    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        MillerMap kept = new();
        List<string> pieces = [];
        string? anchor = null;
        foreach (KeyValuePair<string, MillerValue> field in record)
        {
            if (!explodedFieldRegex.IsMatch(field.Key))
            {
                kept.Put(field.Key, field.Value);
                continue;
            }

            pieces.Add(RecordText.Of(field.Value));
            anchor ??= kept.Count == 0 ? null : kept.Names[^1];
        }

        sink.Emit(pieces.Count == 0 ? record : Implode(kept, anchor, MillerValue.FromString(string.Join(fieldSeparator, pieces))));
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }

    private MillerMap Implode(MillerMap kept, string? anchor, MillerValue imploded)
    {
        if (anchor is not null)
        {
            return RecordSplicing.InsertAfter(kept, anchor, fieldName, imploded);
        }

        kept.PutAtStart(fieldName, imploded);
        return kept;
    }
}
