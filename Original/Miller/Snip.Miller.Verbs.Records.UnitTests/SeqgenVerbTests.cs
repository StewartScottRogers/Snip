using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Records;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class SeqgenVerbTests
{
    [TestMethod]
    [DataRow(new[] { "--stop", "3" }, "i=1\ni=2\ni=3\n", DisplayName = "from 1")]
    [DataRow(new[] { "-f", "n", "--start", "5", "--stop", "1", "--step", "-2" }, "n=5\nn=3\nn=1\n", DisplayName = "negative step")]
    [DataRow(new[] { "--start", "1", "--stop", "2", "--step", "0.25" }, "i=1\ni=1.25\ni=1.5\ni=1.75\ni=2\n", DisplayName = "float step")]
    [DataRow(new[] { "--start", "0.1", "--stop", "0.5", "--step", "0.1" }, "i=0.1\ni=0.2\ni=0.30000000000000004\ni=0.4\ni=0.5\n", DisplayName = "float rounding")]
    [DataRow(new[] { "--start", "0x10", "--stop", "0x12" }, "i=0x10\ni=17\ni=18\n", DisplayName = "the first counter keeps its text")]
    [DataRow(new[] { "--stop", "0" }, "", DisplayName = "stop before start")]
    [DataRow(new[] { "--start", "1", "--stop", "1.0", "--step", "0" }, "", DisplayName = "zero step with equal ends counts nothing")]
    public void Run_Flags_CountsAsMiller(string[] flags, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(SeqgenVerb.Entry).Run("x=1\nx=2\n", flags));

    [TestMethod]
    public void Run_NoFlags_CountsToAHundred()
    {
        string output = new VerbTestRun(SeqgenVerb.Entry).Run(string.Empty);

        Assert.AreEqual(100, output.Count(c => c == '\n'));
        Assert.EndsWith("i=99\ni=100\n", output);
    }

    [TestMethod]
    public void Run_OctalInference_ReadsALeadingZeroAsOctal() =>
        Assert.AreEqual("i=010\ni=9\ni=10\n", new VerbTestRun(SeqgenVerb.Entry) { LeadingZeroIsOctal = true }.Run(string.Empty, "--start", "010", "--stop", "012"));

    [TestMethod]
    public void Run_Counters_CarryTheirOwnContext()
    {
        VerbTestRun run = new(SeqgenVerb.Entry);

        run.Run("x=1\nx=2\nx=3\n", "--stop", "2");

        RecordContext first = new() { RecordNumber = 1, FileRecordNumber = 1, FileName = "seqgen", FileNumber = 1 };
        RecordContext second = first with { RecordNumber = 2, FileRecordNumber = 2 };
        Assert.AreSequenceEqual(new[] { first, second }, run.Contexts);
        Assert.AreEqual(second, run.EndContext);
    }

    [TestMethod]
    [DataRow("--start", "x", "mlr seqgen: start value should be number; got \"x\"\n")]
    [DataRow("--start", "010", "mlr seqgen: start value should be number; got \"010\"\n")]
    [DataRow("--start", "NaN", "mlr seqgen: start value should be number; got \"NaN\"\n")]
    [DataRow("--stop", "", "mlr seqgen: stop value should be number; got \"\"\n")]
    [DataRow("--step", "abc", "mlr seqgen: step value should be number; got \"abc\"\n")]
    [DataRow("--step", "0", "mlr seqgen: step must not be zero unless start == stop\n")]
    public void Run_BadValue_StopsWithMillersMessage(string flag, string value, string expected)
    {
        VerbStoppedException exception = Assert.ThrowsExactly<VerbStoppedException>(() => new VerbTestRun(SeqgenVerb.Entry).Run(string.Empty, flag, value));

        Assert.AreEqual(expected, exception.StandardErrorText);
    }

    [TestMethod]
    [DataRow("-f")]
    [DataRow("--start")]
    [DataRow("--stop")]
    [DataRow("--step")]
    public void Parse_FlagWithoutValue_IsRefused(string flag) =>
        Assert.AreEqual($"mlr seqgen: option \"{flag}\" missing argument(s)\n", new VerbTestRun(SeqgenVerb.Entry).Parse(flag).StandardError);

    [TestMethod]
    public void EndOfStream_SinkWantsNoMore_EndsTheStreamAtTheLastCounterEmitted()
    {
        StoppingSink sink = new(2);
        SeqgenTransformer transformer = new("i", MillerValue.FromInt(1), _ => false, counter => counter);

        transformer.EndOfStream(new RecordContext { RecordNumber = 0, FileRecordNumber = 0, FileName = "(stdin)", FileNumber = 0 }, sink);

        Assert.AreEqual((2, 2L), (sink.Emitted, sink.Ended?.RecordNumber));
    }

    [TestMethod]
    public void Entry_IgnoresInput() => Assert.IsTrue(SeqgenVerb.Entry.IgnoresInput);

    private sealed class StoppingSink(int wanted) : IRecordSink
    {
        public int Emitted { get; private set; }

        public RecordContext? Ended { get; private set; }

        public bool WantsNoMoreRecords => this.Emitted == wanted;

        public void Emit(MillerMap record) => this.Emitted++;

        public void EndStreamAs(RecordContext context) => this.Ended = context;
    }
}
