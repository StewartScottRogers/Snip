using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Tallies;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class RankVerbTests
{
    [TestMethod]
    [DataRow("x=3\nx=abc\nx=\nx=2\nx=true\nx=1.0\nx=1\n", new[] { "-f", "x" }, "x=3,x_rank=4\nx=abc,x_rank=6\nx=,x_rank=5\nx=2,x_rank=3\nx=true,x_rank=7\nx=1.0,x_rank=1\nx=1,x_rank=1\n", DisplayName = "numbers before text")]
    [DataRow("g=a,x=3\ng=b,x=1\nx=9\ng=a,x=1\ng=a,x=3\ng=b\n", new[] { "-f", "x", "-g", "g" }, "g=a,x=3,x_rank=2\ng=b,x=1,x_rank=1\nx=9\ng=a,x=1,x_rank=1\ng=a,x=3,x_rank=2\ng=b\n", DisplayName = "by group")]
    [DataRow("x=1\nx=1.0\nx=1\nx=1\n", new[] { "-f", "x", "--sorted" }, "x=1,x_rank=1\nx=1.0,x_rank=2\nx=1,x_rank=3\nx=1,x_rank=3\n", DisplayName = "--sorted compares neighbours' text")]
    [DataRow("g=a,x=1\ng=b,x=1\nx=1\ng=a,x=1\ng=a,x=2\n", new[] { "-f", "x", "-g", "g", "--sorted" }, "g=a,x=1,x_rank=1\ng=b,x=1,x_rank=1\nx=1\ng=a,x=1,x_rank=1\ng=a,x=2,x_rank=3\n", DisplayName = "--sorted by group")]
    public void Run_Flags_Ranks(string input, string[] flags, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(RankVerb.Entry).Run(input, flags));

    [TestMethod]
    public void Run_NotSorted_RecordsGoOnWithTheContextOfTheEnd()
    {
        VerbTestRun run = new(RankVerb.Entry);

        run.Run("x=1\nx=2\n", "-f", "x");

        Assert.AreSequenceEqual(new[] { 2L, 2L }, run.Contexts.Select(context => context.RecordNumber));
    }

    [TestMethod]
    public void Run_Sorted_RecordsGoOnAsTheyPass()
    {
        VerbTestRun run = new(RankVerb.Entry);

        run.Run("x=1\nx=2\n", "-f", "x", "--sorted");

        Assert.AreSequenceEqual(new[] { 1L, 2L }, run.Contexts.Select(context => context.RecordNumber));
    }

    [TestMethod]
    public void Run_TheVerbsOwnOutput_Panics()
    {
        VerbStoppedException exception = Assert.ThrowsExactly<VerbStoppedException>(() => new VerbTestRun(RankVerb.Entry).Run("x=5\n", "-f", "x,x_rank"));

        Assert.AreEqual((2, "panic: runtime error: invalid memory address or nil pointer dereference\n"), (exception.ExitCode, exception.StandardErrorText));
    }

    [TestMethod]
    public void EndOfStream_ValuesOfEveryType_RankInMillersOrder()
    {
        MillerMap map = new();
        map.Put("a", MillerValue.FromInt(1));
        MillerValue[] values =
        [
            MillerValue.FromMap(map), MillerValue.FromArray([MillerValue.FromInt(1)]), MillerValue.FromString("s"), MillerValue.Null,
            MillerValue.True, MillerValue.FromInt(2), MillerValue.FromArray([MillerValue.FromInt(2)]), MillerValue.FromString("7"),
        ];
        IRecordTransformer transformer = new VerbTestRun(RankVerb.Entry).Parse("-f", "x").Construct(new VerbTestRun(RankVerb.Entry).Surroundings());
        RecordContext context = new() { RecordNumber = 1, FileRecordNumber = 1, FileName = "(stdin)", FileNumber = 1 };
        RecordListSink sink = new();

        foreach (MillerValue value in values)
        {
            MillerMap record = new();
            record.Put("x", value);
            transformer.TransformRecord(record, context, sink);
        }

        transformer.EndOfStream(context, sink);

        Assert.AreSequenceEqual(new[] { 7L, 5L, 4L, 8L, 2L, 1L, 5L, 3L }, sink.Records.Select(record => record.Get("x_rank").IntValue));
    }

    [TestMethod]
    [DataRow(new string[0], "mlr rank: -f field names required\n")]
    [DataRow(new[] { "-f" }, "mlr rank: option \"-f\" missing argument(s)\n")]
    [DataRow(new[] { "-g" }, "mlr rank: option \"-g\" missing argument(s)\n")]
    public void Parse_BadFlags_AreRefused(string[] flags, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(RankVerb.Entry).Parse(flags).StandardError);
}
