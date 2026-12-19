using System.Text.RegularExpressions;
using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Basic;

/// <summary><c>having-fields</c>' record transformer.</summary>
/// <param name="criterion">The test.</param>
/// <param name="fieldNames">The names, for the name tests.</param>
/// <param name="regex">The regex, for the regex tests.</param>
internal sealed class HavingFieldsTransformer(HavingFieldsCriterion criterion, IReadOnlyList<string> fieldNames, Regex? regex) : IRecordTransformer
{
    private readonly HashSet<string> fieldNameSet = new(fieldNames, StringComparer.Ordinal);

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        if (this.Passes(record))
        {
            sink.Emit(record);
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }

    private bool Passes(MillerMap record) => criterion switch
    {
        HavingFieldsCriterion.AtLeast => fieldNames.Count > 0 && record.Names.Count(this.fieldNameSet.Contains) >= fieldNames.Count,
        HavingFieldsCriterion.WhichAre => record.Count == fieldNames.Count && record.Names.All(this.fieldNameSet.Contains),
        HavingFieldsCriterion.AtMost => record.Names.All(this.fieldNameSet.Contains),
        HavingFieldsCriterion.AllMatching => record.Names.All(regex!.IsMatch),
        HavingFieldsCriterion.AnyMatching => record.Names.Any(regex!.IsMatch),
        _ => !record.Names.Any(regex!.IsMatch),
    };
}
