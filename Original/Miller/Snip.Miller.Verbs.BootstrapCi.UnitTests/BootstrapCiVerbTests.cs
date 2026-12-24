using Snip.Miller.Dsl.Functions;
using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.BootstrapCi;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0, with <c>--seed 1</c>, unless its test says otherwise.</summary>
[TestClass]
public sealed class BootstrapCiVerbTests
{
    private const string FiveRecords = "x=1\nx=2\nx=3\nx=4\nx=5\n";

    [TestMethod]
    [DataRow("-f x", "x_mean=3,x_mean_lo=1.8,x_mean_hi=4.2")]
    [DataRow("-f x,x -a mean,mean", "x_mean=3,x_mean_lo=2.1,x_mean_hi=3.9")]
    [DataRow("-f x -a skewness", "x_skewness=0,x_skewness_lo=-0.8229083174456502,x_skewness_hi=0.9237604307034012", DisplayName = "a resample of equal values gives a NaN, which Go's sort leaves in its own place")]
    [DataRow("-i -f x -a p10,mode -n 50 -c 0.9", "x_p10=1.4,x_p10_lo=1,x_p10_hi=3,x_mode=1,x_mode_lo=(error),x_mode_hi=(error)")]
    [DataRow("-f x -a mode,antimode,distinct_count,count -n 20", "x_mode=1,x_mode_lo=1,x_mode_hi=5,x_antimode=1,x_antimode_lo=1,x_antimode_hi=5,x_distinct_count=5,x_distinct_count_lo=2,x_distinct_count_hi=4,x_count=5,x_count_lo=5,x_count_hi=5")]
    [DataRow("-f x -c nan", "x_mean=3,x_mean_lo=1,x_mean_hi=1")]
    [DataRow("-f nosuch", "")]
    [DataRow("-f nosuch -n 9223372036854775807", "")]
    public void Run_FiveRecords_GivesMlrsDigits(string flags, string expected) =>
        Assert.AreEqual(expected + "\n", new VerbTestRun(BootstrapCiVerb.Entry).Run(FiveRecords, flags.Split(' ')));

    [TestMethod]
    public void Run_GroupsWithMissingAndEmptyValues_LeavesThemOut()
    {
        const string Input = "g=a,x=1\ng=b,x=5,y=2\nx=9\ng=a,x=\ng=a,x=8,y=7\ng=b,y=4\ng=c\ng=,x=3\n";
        const string Expected =
            "g=a,x_mean=4.5,x_mean_lo=1,x_mean_hi=8,y_mean=7,y_mean_lo=7,y_mean_hi=7\n" +
            "g=b,x_mean=5,x_mean_lo=5,x_mean_hi=5,y_mean=3,y_mean_lo=2,y_mean_hi=4\n" +
            "g=c\n" +
            "g=,x_mean=3,x_mean_lo=3,x_mean_hi=3\n";

        string actual = new VerbTestRun(BootstrapCiVerb.Entry).Run(Input, "-f", "x,y", "-g", "g", "-n", "25");

        Assert.AreEqual(Expected, actual);
    }

    [TestMethod]
    public void Run_ValuesThatAreNotNumbers_GivesMlrsText()
    {
        string actual = new VerbTestRun(BootstrapCiVerb.Entry).Run("x=a\nx=\nx=3\nx=abc\n", "-f", "x", "-a", "mean,var,min,p50,null_count", "-n", "30");

        Assert.AreEqual(
            "x_mean=3,x_mean_lo=3,x_mean_hi=,x_var=,x_var_lo=0,x_var_hi=,x_min=3,x_min_lo=3,x_min_hi=a,x_p50=a,x_p50_lo=3,x_p50_hi=abc,x_null_count=0,x_null_count_lo=0,x_null_count_hi=0\n",
            actual);
    }

    [TestMethod]
    public void Run_NoRecords_GivesNone() =>
        Assert.AreEqual(string.Empty, new VerbTestRun(BootstrapCiVerb.Entry).Run(string.Empty, "-f", "x"));

    /// <summary>The verbs after this one draw from the same numbers, so its last draw comes before its first record.</summary>
    [TestMethod]
    public void EndOfStream_TwoGroups_DrawsForBothBeforeEmittingEither()
    {
        CountingRandomSource source = new();
        VerbTestRun run = new(BootstrapCiVerb.Entry) { RandomSource = source };
        IRecordTransformer transformer = run.Parse("-f", "x", "-g", "g", "-n", "3").Construct(run.Surroundings());
        RecordContext context = new() { RecordNumber = 1, FileRecordNumber = 1, FileName = "in", FileNumber = 1 };
        DrawNotingSink sink = new(source);
        foreach (int group in new[] { 1, 2 })
        {
            MillerMap record = new();
            record.Put("g", MillerValue.FromInt(group));
            record.Put("x", MillerValue.FromInt(group));
            transformer.TransformRecord(record, context, sink);
        }

        transformer.EndOfStream(context, sink);

        Assert.AreSequenceEqual(new[] { 6, 6 }, sink.DrawsAtEmit);
    }

    /// <summary>A map can be the estimate and both ends of its interval; each output field has a copy of its own.</summary>
    [TestMethod]
    public void Run_MapAsStatistic_GivesEachFieldItsOwnCopy()
    {
        MillerMap inner = new();
        inner.Put("b", MillerValue.FromInt(3));
        MillerMap record = new();
        record.Put("x", MillerValue.FromMap(inner));

        MillerMap output = new VerbTestRun(BootstrapCiVerb.Entry).RunOn([record], "-f", "x", "-a", "p50", "-n", "2")[0];
        output.Get("x_p50").MapValue.Put("b", MillerValue.FromInt(9));

        Assert.AreEqual("3", output.Get("x_p50_lo").MapValue.Get("b").OutputText);
        Assert.AreEqual("3", output.Get("x_p50_hi").MapValue.Get("b").OutputText);
    }

    /// <summary>Not measured: mlr takes minutes over these. A walk that calls itself would end the process in a stack overflow.</summary>
    [TestMethod]
    public void Run_ValuesNestedAHundredThousandDeep_AreGroupedAndCounted()
    {
        const int Levels = 100_000;

        IReadOnlyList<MillerMap> records = new VerbTestRun(BootstrapCiVerb.Entry)
            .RunOn(VerbTestRun.DeepRecords(Levels, Levels - 1, Levels), "-f", "a,x", "-g", "a", "-a", "distinct_count,p50,max", "-n", "2");

        Assert.HasCount(2, records);
        Assert.AreEqual("1", records[0].Get("a_distinct_count_hi").OutputText);
        Assert.AreEqual("3", records[0].Get("x_max").OutputText);
    }

    /// <summary>Not measured: it ends as Go does when memory runs out, before it takes hours and all of the memory to get there (ADR-0288).</summary>
    [TestMethod]
    public void Run_MoreResamplesThanAnArrayHolds_StopsBeforeDrawing()
    {
        CountingRandomSource source = new();

        VerbStoppedException stop = Assert.ThrowsExactly<VerbStoppedException>(
            () => new VerbTestRun(BootstrapCiVerb.Entry) { RandomSource = source }.Run(FiveRecords, "-f", "x", "-n", "9223372036854775807"));

        Assert.AreEqual(("fatal error: runtime: out of memory\n", 2, 0), (stop.StandardErrorText, stop.ExitCode, source.Draws));
    }

    [TestMethod]
    public void Run_MemoryRunsOutWhileResampling_StopsAsGoDoes()
    {
        CountingRandomSource source = new() { DrawsBeforeMemoryRunsOut = 7 };

        VerbStoppedException stop = Assert.ThrowsExactly<VerbStoppedException>(
            () => new VerbTestRun(BootstrapCiVerb.Entry) { RandomSource = source }.Run(FiveRecords, "-f", "x"));

        Assert.AreEqual(("fatal error: runtime: out of memory\n", 2), (stop.StandardErrorText, stop.ExitCode));
    }

    /// <summary>The run is cancelled at a draw, and no further one is made of the ten thousand million there would be.</summary>
    [TestMethod]
    [Timeout(120_000)]
    public void Run_CancelledWhileItDraws_StopsAtTheNextDraw()
    {
        using CancellationTokenSource cancelling = new();
        CountingRandomSource source = new() { CancelledAtDraw = (7, cancelling) };

        Assert.ThrowsExactly<OperationCanceledException>(
            () => new VerbTestRun(BootstrapCiVerb.Entry) { RandomSource = source, Cancellation = cancelling.Token }.Run(FiveRecords, "-f", "x", "-n", "2000000000"));

        Assert.AreEqual(7, source.Draws);
    }

    [TestMethod]
    public void Run_InterpolatingWithALevelThatIsNotANumber_PanicsAsMlrDoes()
    {
        VerbStoppedException stop = Assert.ThrowsExactly<VerbStoppedException>(
            () => new VerbTestRun(BootstrapCiVerb.Entry).Run(FiveRecords, "-f", "x", "-i", "-c", "nan"));

        Assert.AreEqual(("panic: runtime error: index out of range [-9223372036854775807]\n", 2), (stop.StandardErrorText, stop.ExitCode));
    }

    [TestMethod]
    [DataRow("nosuch")]
    [DataRow("first")]
    [DataRow("last")]
    [DataRow("p101")]
    public void Construct_UnknownStatistic_StopsWithMlrsMessage(string name)
    {
        VerbTestRun run = new(BootstrapCiVerb.Entry);
        VerbParseResult parse = run.Parse("-f", "x", "-a", $"mean,{name}");

        VerbStoppedException stop = Assert.ThrowsExactly<VerbStoppedException>(() => parse.Construct(run.Surroundings()));

        Assert.AreEqual(($"mlr bootstrap-ci: accumulator \"{name}\" not found\n", 1), (stop.StandardErrorText, stop.ExitCode));
    }

    [TestMethod]
    [DataRow("", "-f option is required")]
    [DataRow("-f", "option \"-f\" missing argument(s)")]
    [DataRow("-f x -q", "option \"-q\" not recognized")]
    [DataRow("-f x -n 0", "-n argument must be positive; got 0")]
    [DataRow("-f x -n -5", "-n argument must be positive; got -5")]
    [DataRow("-f x -n 99999999999999999999", "could not scan flag \"99999999999999999999\" argument \"99999999999999999999\" as int")]
    [DataRow("-f x -c 0", "-c argument must be strictly between 0 and 1; got 0")]
    [DataRow("-f x -c 1", "-c argument must be strictly between 0 and 1; got 1")]
    [DataRow("-f x -c -0.5", "-c argument must be strictly between 0 and 1; got -0.5")]
    [DataRow("-f x -c x", "could not scan flag \"x\" argument \"x\" as float")]
    public void Parse_BadFlag_GivesMlrsMessage(string flags, string expected)
    {
        VerbParseResult result = new VerbTestRun(BootstrapCiVerb.Entry).Parse(flags.Split(' ', StringSplitOptions.RemoveEmptyEntries));

        Assert.AreEqual(($"mlr bootstrap-ci: {expected}\n", 1), (result.StandardError, result.ExitCode));
    }

    /// <summary>Draws 0, 1, 2 and so on, counts the draws, and can run out of memory at one of them.</summary>
    private sealed class CountingRandomSource : IMillerRandomSource
    {
        public int Draws { get; private set; }

        public int DrawsBeforeMemoryRunsOut { get; init; } = int.MaxValue;

        public (int Draw, CancellationTokenSource Cancelling)? CancelledAtDraw { get; init; }

        public double NextFloat64() => throw new NotSupportedException();

        public uint NextUInt32() => throw new NotSupportedException();

        public long NextInt63()
        {
            long drawn = this.Draws < this.DrawsBeforeMemoryRunsOut ? this.Draws++ : throw new InsufficientMemoryException();
            if (this.CancelledAtDraw is { } at && at.Draw == this.Draws)
            {
                at.Cancelling.Cancel();
            }

            return drawn;
        }
    }

    private sealed class DrawNotingSink(CountingRandomSource source) : IRecordSink
    {
        public List<int> DrawsAtEmit { get; } = [];

        public void Emit(MillerMap record) => this.DrawsAtEmit.Add(source.Draws);

        public void Emit(MillerMap record, RecordContext context) => this.Emit(record);
    }
}
