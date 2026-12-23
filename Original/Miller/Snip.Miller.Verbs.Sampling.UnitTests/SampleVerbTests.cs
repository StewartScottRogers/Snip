using System.Diagnostics;
using Snip.Miller.Dsl.Functions;
using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Sampling;

/// <summary>Every expected output is measured from the pinned mlr 6.24.0, with <c>--seed 1</c>.</summary>
[TestClass]
public sealed class SampleVerbTests
{
    private const string FiveRecords = "x=1\nx=2\nx=3\nx=4\nx=5\n";

    [TestMethod]
    [DataRow(new[] { "-k", "2" }, "x=1\nx=5\n", DisplayName = "fewer than came in")]
    [DataRow(new[] { "-k", "2", "-g", "" }, "x=1\nx=5\n", DisplayName = "no group-by names")]
    [DataRow(new[] { "-k", "9" }, FiveRecords, DisplayName = "more than came in")]
    [DataRow(new[] { "-k", "0" }, "", DisplayName = "none")]
    [DataRow(new[] { "-k", "1", "-g", "y" }, "", DisplayName = "no record has the group-by field")]
    public void Run_SeedOne_KeepsMlrsRecords(string[] flags, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(SampleVerb.Entry).Run(FiveRecords, flags));

    [TestMethod]
    public void Run_GroupBy_GivesGroupsInFirstSeenOrderWithEachRecordsContext()
    {
        VerbTestRun run = new(SampleVerb.Entry);

        string output = run.Run("x=1,y=b\nx=2,y=\nx=3\nx=4,y=b\n", "-k", "2", "-g", "y");

        Assert.AreEqual("x=1,y=b\nx=4,y=b\nx=2,y=\n", output);
        Assert.AreSequenceEqual(new long[] { 1, 4, 2 }, run.Contexts.Select(context => context.RecordNumber));
    }

    [TestMethod]
    public void Run_SeedNotFixed_KeepsAtMostKOfEachGroupAndNoneTwice()
    {
        long seed = Stopwatch.GetTimestamp();
        string input = string.Concat(Enumerable.Range(1, 1000).Select(number => $"g={(number <= 3 ? "few" : $"many{number % 4}")},x={number}\n"));

        string[] output = new VerbTestRun(SampleVerb.Entry) { RandomSource = new MillerRandomSource(seed) }
            .Run(input, "-k", "5", "-g", "g").Split('\n', StringSplitOptions.RemoveEmptyEntries);

        Assert.AreSequenceEqual(new[] { 3, 5, 5, 5, 5 }, output.CountBy(line => line.Split(',')[0]).Select(group => group.Value), $"seed {seed}");
        Assert.HasCount(output.Length, output.Distinct(), $"seed {seed}");
    }

    [TestMethod]
    public void Run_GroupByMapOrArray_GroupsEqualOnes()
    {
        MillerValue map = MillerValue.FromMap(OneField("a", MillerValue.FromInt(1)));
        MillerValue sameMap = MillerValue.FromMap(OneField("a", MillerValue.FromInt(1)));
        MillerValue array = MillerValue.FromArray([MillerValue.FromInt(1)]);
        VerbTestRun run = new(SampleVerb.Entry);
        GroupingKey key = new(["m"], run.Surroundings().FindFunction("json_stringify", 2));

        Assert.AreEqual("{\n  \"a\": 1\n}", key.Of(OneField("m", map)));
        Assert.AreEqual(key.Of(OneField("m", map)), key.Of(OneField("m", sameMap)));
        Assert.AreEqual("[1]", key.Of(OneField("m", array)));
    }

    [TestMethod]
    public void Run_ReservoirLongerThanGoCanMake_Panics()
    {
        VerbStoppedException panic = Assert.ThrowsExactly<VerbStoppedException>(() => new VerbTestRun(SampleVerb.Entry).Run(FiveRecords, "-k", "35184372088833"));

        Assert.AreEqual(("panic: runtime error: makeslice: len out of range\n", 2), (panic.StandardErrorText, panic.ExitCode));
    }

    [TestMethod]
    public void TransformRecord_DrawBelowRecordNumberZero_Panics()
    {
        VerbTestRun run = new(SampleVerb.Entry);
        IRecordTransformer transformer = run.Parse("-k", "0").Construct(run.Surroundings());
        RecordContext beforeAnyRecord = new() { RecordNumber = 0, FileRecordNumber = 0, FileName = "(stdin)", FileNumber = 1 };

        VerbStoppedException panic = Assert.ThrowsExactly<VerbStoppedException>(() => transformer.TransformRecord(new MillerMap(), beforeAnyRecord, new RecordListSink()));

        Assert.AreEqual(("panic: runtime error: integer divide by zero\n", 2), (panic.StandardErrorText, panic.ExitCode));
    }

    [TestMethod]
    [DataRow(new string[0], "mlr sample: sample count must be non-negative\n", 1)]
    [DataRow(new[] { "-k", "-1" }, "mlr sample: sample count must be non-negative\n", 1)]
    [DataRow(new[] { "-k", "x" }, "mlr sample: could not scan flag \"x\" argument \"x\" as int\n", 1)]
    [DataRow(new[] { "-k" }, "panic: runtime error: index out of range [3] with length 3\n", 2)]
    [DataRow(new[] { "-g" }, "mlr sample: option \"-g\" missing argument(s)\n", 1)]
    [DataRow(new[] { "-q" }, "mlr sample: option \"-q\" not recognized\n", 1)]
    public void Parse_BadFlag_GivesMlrsMessage(string[] flags, string expected, int expectedExitCode)
    {
        VerbParseResult result = new VerbTestRun(SampleVerb.Entry).Parse(flags);

        Assert.AreEqual((expected, expectedExitCode), (result.StandardError, result.ExitCode));
    }

    private static MillerMap OneField(string name, MillerValue value)
    {
        MillerMap map = new();
        map.Put(name, value);
        return map;
    }
}
