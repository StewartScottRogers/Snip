using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Values;

/// <summary>Runs a verb over one record made by the test, for values DKVP text cannot give.</summary>
internal static class SingleRecordRun
{
    /// <summary>Gives the value a verb makes of one field.</summary>
    /// <param name="entry">The verb.</param>
    /// <param name="value">The field's value.</param>
    /// <param name="flags">The arguments after the verb's name.</param>
    /// <returns>The field's value in the record the verb emits.</returns>
    public static MillerValue Change(VerbEntry entry, MillerValue value, params string[] flags)
    {
        VerbTestRun run = new(entry);
        MillerMap record = new();
        record.Put("a", value);
        RecordListSink sink = new();
        RecordContext context = new() { RecordNumber = 1, FileRecordNumber = 1, FileName = "(stdin)", FileNumber = 1 };
        run.Parse(flags).Construct(run.Surroundings()).TransformRecord(record, context, sink);
        return sink.Records.Single().Get("a");
    }
}
