using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Tallies;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class CountSimilarVerbTests
{
    private const string Input = "g=a,h=1\ng=b,h=1\nh=9\ng=a,h=2\n";

    [TestMethod]
    [DataRow(new[] { "-g", "g" }, "g=a,h=1,count=2\ng=a,h=2,count=2\ng=b,h=1,count=1\n", DisplayName = "groups together, a record without the field dropped")]
    [DataRow(new[] { "-g", "h", "-o", "g" }, "g=2,h=1\ng=2,h=1\nh=9,g=1\ng=1,h=2\n", DisplayName = "-o names a field the records have")]
    public void Run_Flags_CountsGroups(string[] flags, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(CountSimilarVerb.Entry).Run(Input, flags));

    [TestMethod]
    public void Run_Records_KeepTheContextTheyWereReadWith()
    {
        VerbTestRun run = new(CountSimilarVerb.Entry);

        run.Run(Input, "-g", "g");

        Assert.AreSequenceEqual(new[] { 1L, 4L, 2L }, run.Contexts.Select(context => context.RecordNumber));
    }

    [TestMethod]
    [DataRow(new string[0], "mlr count-similar: -g field names required\n")]
    [DataRow(new[] { "-g" }, "mlr count-similar: option \"-g\" missing argument(s)\n")]
    [DataRow(new[] { "-o" }, "mlr count-similar: option \"-o\" missing argument(s)\n")]
    public void Parse_BadFlags_AreRefused(string[] flags, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(CountSimilarVerb.Entry).Parse(flags).StandardError);
}
