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
}
