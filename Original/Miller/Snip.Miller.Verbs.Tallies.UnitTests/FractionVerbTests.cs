using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Tallies;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class FractionVerbTests
{
    private const string Grouped = "g=a,x=3\ng=b,x=1\nx=9\ng=a,x=1\ng=a,x=\ng=b\n";
    private const string NilPointer = "panic: runtime error: invalid memory address or nil pointer dereference\n";

    [TestMethod]
    [DataRow(Grouped, new[] { "-f", "x", "-g", "g", "-c", "-p" }, "g=a,x=3,x_cumulative_percent=75\ng=b,x=1,x_cumulative_percent=100\nx=9\ng=a,x=1,x_cumulative_percent=100\ng=a,x=,x_cumulative_percent=\ng=b\n", DisplayName = "cumulative percents by group")]
    [DataRow("x=0x10\nx=1.5\n", new[] { "-f", "x", "-p" }, "x=0x10,x_percent=91.42857142857143\nx=1.5,x_percent=8.571428571428571\n", DisplayName = "percents")]
    [DataRow("x=5\nx=7\n", new[] { "-f", "x,x" }, "x=5,x_fraction=0.20833333333333334\nx=7,x_fraction=0.2916666666666667\n", DisplayName = "a field named twice is summed twice")]
    [DataRow("x=5\nx=7\n", new[] { "-f", "x,x", "-c" }, "x=5,x_cumulative_fraction=0.4166666666666667\nx=7,x_cumulative_fraction=1\n", DisplayName = "a field named twice runs on twice")]
    [DataRow("x=0\nx=0\n", new[] { "-f", "x" }, "x=0,x_fraction=0\nx=0,x_fraction=0\n", DisplayName = "0/0 is 0")]
    [DataRow("x=1\nx=-1\n", new[] { "-f", "x" }, "x=1,x_fraction=(error)\nx=-1,x_fraction=(error)\n", DisplayName = "1/0 is an error")]
    [DataRow("x=0\n", new[] { "-f", "x,x_fraction" }, "x=0,x_fraction=0,x_fraction_fraction=0\n", DisplayName = "a zero needs no sum")]
    public void Run_Flags_GivesShares(string input, string[] flags, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(FractionVerb.Entry).Run(input, flags));

    [TestMethod]
    public void Run_Records_GoOnWithTheContextOfTheEnd()
    {
        VerbTestRun run = new(FractionVerb.Entry);

        run.Run("x=1\nx=2\n", "-f", "x");

        Assert.AreSequenceEqual(new[] { 2L, 2L }, run.Contexts.Select(context => context.RecordNumber));
    }

    [TestMethod]
    [DataRow("x=abc\n", "x", 1, "mlr: couldn't parse \"abc\" as number.", DisplayName = "text")]
    [DataRow("x=\nx=1\n", "x", 2, "panic: assignment to entry in nil map\n", DisplayName = "the group's first record has no number")]
    [DataRow("x=1\ny=2\n", "x,y", 2, "panic: assignment to entry in nil map\n", DisplayName = "a field that comes later in the group")]
    [DataRow("x=5\n", "x,x_fraction", 2, NilPointer, DisplayName = "the verb's own output")]
    public void Run_BadValue_StopsAsMlr(string input, string fieldNames, int expectedExitCode, string expected)
    {
        VerbStoppedException exception = Assert.ThrowsExactly<VerbStoppedException>(() => new VerbTestRun(FractionVerb.Entry).Run(input, "-f", fieldNames));

        Assert.AreEqual((expectedExitCode, expected), (exception.ExitCode, exception.StandardErrorText));
    }

    [TestMethod]
    public void Run_CumulativeOfTheVerbsOwnOutput_Panics() =>
        Assert.AreEqual(NilPointer, Assert.ThrowsExactly<VerbStoppedException>(() => new VerbTestRun(FractionVerb.Entry).Run("x=5\n", "-c", "-f", "x,x_cumulative_fraction")).StandardErrorText);

    [TestMethod]
    [DataRow(new string[0], "mlr fraction: -f field names required\n")]
    [DataRow(new[] { "-f" }, "mlr fraction: option \"-f\" missing argument(s)\n")]
    [DataRow(new[] { "-g" }, "mlr fraction: option \"-g\" missing argument(s)\n")]
    public void Parse_BadFlags_AreRefused(string[] flags, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(FractionVerb.Entry).Parse(flags).StandardError);
}
