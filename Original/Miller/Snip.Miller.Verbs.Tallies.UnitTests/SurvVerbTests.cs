using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Tallies;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class SurvVerbTests
{
    [TestMethod]
    [DataRow("d=5,s=1\nd=3,s=0\nd=8,s=1\nd=5,s=1\nd=9,s=0\nd=7\ns=1\n", "time=5,survival=0.5\ntime=8,survival=0.25\ntime=9,survival=0.25\n", DisplayName = "censored rows, and rows without a field")]
    [DataRow("d=0,s=1\nd=-0.0,s=1\nd=3,s=2\n", "time=-0,survival=0.33333333333333337\ntime=3,survival=0\n", DisplayName = "the last zero's sign")]
    [DataRow("a=1\n", "", DisplayName = "no rows")]
    public void Run_Rows_EstimatesTheCurve(string input, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(SurvVerb.Entry).Run(input, "-d", "d", "-s", "s"));

    [TestMethod]
    public void Run_OneFieldForBoth_ReadsTheStatusAsTheTime() =>
        Assert.AreEqual("time=1,survival=0\n", new VerbTestRun(SurvVerb.Entry).Run("d=5\nd=0\nd=7\n", "-d", "d", "-s", "d"));

    [TestMethod]
    [DataRow(new[] { double.NaN, 1, 3 }, new[] { 1, 0.5, 3, 0 }, DisplayName = "NaN beside numbers is left out")]
    [DataRow(new[] { double.NaN, double.NaN }, new[] { double.NaN, double.NaN }, DisplayName = "NaN alone")]
    public void Estimate_NotANumber_IsAsInGosMap(double[] times, double[] expected) =>
        Assert.AreSequenceEqual(expected, SurvivalCurve.Estimate([.. times.Select(time => (time, true))]).SelectMany(point => new[] { point.Time, point.Survival }));

    [TestMethod]
    [DataRow("d=,s=1\n", "mlr: couldn't parse \"\" as number.")]
    [DataRow("d=1,s=abc\n", "mlr: couldn't parse \"abc\" as number.")]
    public void Run_ValueThatIsNotANumber_Stops(string input, string expected) =>
        Assert.AreEqual(expected, Assert.ThrowsExactly<VerbStoppedException>(() => new VerbTestRun(SurvVerb.Entry).Run(input, "-d", "d", "-s", "s")).StandardErrorText);

    [TestMethod]
    [DataRow(new[] { "-s", "s" }, "mlr surv: -d option is required\n")]
    [DataRow(new[] { "-d", "d" }, "mlr surv: -s option is required\n")]
    [DataRow(new[] { "-d", "", "-s", "s" }, "mlr surv: -d option is required\n")]
    public void Construct_MissingFlag_Stops(string[] flags, string expected) =>
        Assert.AreEqual(expected, Assert.ThrowsExactly<VerbStoppedException>(() => new VerbTestRun(SurvVerb.Entry).Run(string.Empty, flags)).StandardErrorText);

    [TestMethod]
    [DataRow("-d")]
    [DataRow("-s")]
    public void Parse_FlagWithoutValue_IsRefused(string flag) =>
        Assert.AreEqual($"mlr surv: {flag} requires an argument\n", new VerbTestRun(SurvVerb.Entry).Parse(flag).StandardError);

    [TestMethod]
    [DataRow("-h")]
    [DataRow("--help")]
    public void Parse_Help_GivesTheUsage(string flag) =>
        Assert.AreEqual(SurvVerb.Entry.Usage, new VerbTestRun(SurvVerb.Entry).Parse("-d", "d", flag).StandardOutput);

    [TestMethod]
    public void Parse_UnknownFlag_IsLeftToTheMainFlags() =>
        Assert.AreEqual(3, new VerbTestRun(SurvVerb.Entry).Parse("-d", "d", "-x").NextArgumentIndex);
}
