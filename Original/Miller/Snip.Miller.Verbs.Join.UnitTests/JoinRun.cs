using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Join;

/// <summary>Runs <c>join</c> as mlr does: its flags, then the right files' records in order, then the end of stream.</summary>
internal static class JoinRun
{
    /// <summary>Parses <c>join</c> and its flags, which must parse, and runs the right files through it.</summary>
    /// <param name="joinFlags">The flags after <c>join</c>.</param>
    /// <param name="left">The left file's DKVP lines.</param>
    /// <param name="rightFiles">Each right file's DKVP lines, in command-line order.</param>
    /// <returns>The output records as DKVP lines.</returns>
    internal static string[] Run(string[] joinFlags, string[] left, params string[][] rightFiles)
    {
        JoinParse parse = JoinVerb.Parse(["join", .. joinFlags], 0, new FakeLeftFileFormat());
        Assert.AreEqual(JoinParseOutcome.Parsed, parse.Outcome, parse.ErrorMessage);
        IRecordTransformer transformer = JoinVerb.CreateTransformer(parse.Options!, new FakeLeftRecordSource(left));
        RecordListSink sink = new();
        long recordNumber = 0;
        for (int file = 0; file < rightFiles.Length; file++)
        {
            for (int line = 0; line < rightFiles[file].Length; line++)
            {
                RecordContext context = new() { RecordNumber = ++recordNumber, FileRecordNumber = line + 1, FileName = $"right{file + 1}.dkvp", FileNumber = file + 1 };
                transformer.TransformRecord(Dkvp.Parse(rightFiles[file][line]), context, sink);
            }
        }

        transformer.EndOfStream(new RecordContext { RecordNumber = recordNumber, FileRecordNumber = 0, FileName = "(stdin)", FileNumber = rightFiles.Length }, sink);
        return [.. sink.Records.Select(Dkvp.Show)];
    }

    /// <summary>Parses <c>join</c> and its flags, which must parse, and runs one right file, <c>right.dkvp</c>, through it.</summary>
    /// <param name="joinFlags">The flags after <c>join</c>.</param>
    /// <param name="left">The left file's DKVP lines.</param>
    /// <param name="right">The right file's DKVP lines.</param>
    /// <returns>The context of each output record.</returns>
    internal static string[] Contexts(string[] joinFlags, string[] left, string[] right) => [.. RunNotingContexts(joinFlags, left, right).Contexts];

    /// <summary>Runs as <see cref="Contexts"/> does, with the right file under the header <c>id,rv</c>.</summary>
    /// <param name="joinFlags">The flags after <c>join</c>.</param>
    /// <param name="left">The left file's DKVP lines.</param>
    /// <param name="right">The right file's DKVP lines.</param>
    /// <returns>The header each output record comes out with, its names joined with commas.</returns>
    internal static string[] Headers(string[] joinFlags, string[] left, string[] right) => [.. RunNotingContexts(joinFlags, left, right).Headers];

    private static ContextSink RunNotingContexts(string[] joinFlags, string[] left, string[] right)
    {
        JoinParse parse = JoinVerb.Parse(["join", .. joinFlags], 0, new FakeLeftFileFormat());
        IRecordTransformer transformer = JoinVerb.CreateTransformer(parse.Options!, new FakeLeftRecordSource(left));
        ContextSink sink = new();
        for (int line = 0; line < right.Length; line++)
        {
            sink.Current = new() { RecordNumber = line + 1, FileRecordNumber = line + 1, FileName = "right.dkvp", FileNumber = 1, HeaderFieldNames = ["id", "rv"] };
            transformer.TransformRecord(Dkvp.Parse(right[line]), sink.Current, sink);
        }

        transformer.EndOfStream(sink.Current, sink);
        return sink;
    }
}
