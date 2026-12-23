namespace Snip.Miller.Verbs.Fields;

/// <summary>Runs one verb over records built in the test, for values DKVP text cannot hold, such as maps.</summary>
internal static class TransformerRun
{
    /// <summary>Runs the verb on one record.</summary>
    /// <param name="entry">The verb.</param>
    /// <param name="record">The record.</param>
    /// <param name="flags">The arguments after the verb's name.</param>
    /// <returns>The record it gives.</returns>
    public static MillerMap On(VerbEntry entry, MillerMap record, params string[] flags)
    {
        VerbTestRun run = new(entry);
        RecordContext context = new() { RecordNumber = 1, FileRecordNumber = 1, FileName = "(stdin)", FileNumber = 1 };
        RecordListSink sink = new();
        IRecordTransformer transformer = run.Parse(flags).Construct(run.Surroundings());
        transformer.TransformRecord(record, context, sink);
        transformer.EndOfStream(context, sink);
        return sink.Records.Single();
    }

    /// <summary>Makes a map.</summary>
    /// <param name="fields">Its fields, in order.</param>
    /// <returns>The map.</returns>
    public static MillerMap Map(params (string Name, MillerValue Value)[] fields)
    {
        MillerMap map = new();
        foreach ((string name, MillerValue value) in fields)
        {
            map.Put(name, value);
        }

        return map;
    }
}
