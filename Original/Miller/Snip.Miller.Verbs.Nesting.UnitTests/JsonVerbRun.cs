using Snip.Miller.Formats.Json;
using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Nesting;

/// <summary>Runs a verb over one record given as JSON, since the DKVP text <see cref="VerbTestRun.Run"/> takes and gives cannot hold a map.</summary>
internal static class JsonVerbRun
{
    /// <summary>Runs the verb.</summary>
    /// <param name="run">The verb and its surroundings.</param>
    /// <param name="record">The record, as a JSON object.</param>
    /// <param name="flags">The arguments after the verb's name.</param>
    /// <returns>The one record emitted, as JSON on one line.</returns>
    public static string Run(VerbTestRun run, string record, params string[] flags)
    {
        VerbParseResult parse = run.Parse(flags);
        Assert.AreEqual(VerbParseOutcome.Parsed, parse.Outcome, parse.StandardError);
        IRecordTransformer transformer = parse.Construct(run.Surroundings());
        RecordContext context = new() { RecordNumber = 1, FileRecordNumber = 1, FileName = "(stdin)", FileNumber = 1 };
        RecordListSink sink = new();
        MillerValue input = JsonText.Parse(record, MillerValue.InferFromText) ?? throw new ArgumentException("Not JSON.", nameof(record));

        transformer.TransformRecord(input.MapValue, context, sink);
        transformer.EndOfStream(context, sink);

        return JsonText.Write(MillerValue.FromMap(sink.Records.Single()), multiLine: false);
    }
}
