namespace Snip.Miller;

[TestClass]
public sealed class MillerHelpTests
{
    [TestMethod]
    [DataRow(new[] { "-L" }, "mlr -L", DisplayName = "-L")]
    [DataRow(new[] { "-f" }, "mlr -f", DisplayName = "-f")]
    [DataRow(new[] { "help", "topics" }, "mlr help topics", DisplayName = "help topics")]
    [DataRow(new[] { "regtest" }, "mlr regtest", DisplayName = "other terminal")]
    public void NotYetPorted_UnportedHelp_AnswersExitTwo(string[] arguments, string what)
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run(arguments);

        Assert.AreEqual((2, string.Empty, $"snip data: {what} is not yet ported from Miller.\n"), (exitCode, output, error));
    }

    [TestMethod]
    [DataRow(new[] { "--icsv", "tail", "in.csv" }, DisplayName = "first verb")]
    [DataRow(new[] { "--icsv", "cat", "then", "tail", "in.csv" }, DisplayName = "after then")]
    public void NotYetPorted_VerbLeftOutOfThePortedVerbs_AnswersExitTwo(string[] arguments)
    {
        FakeMillerSystem system = new();
        system.PortedVerbs.Remove("tail");

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, string.Empty, arguments);

        Assert.AreEqual((2, string.Empty, "snip data: verb tail is not yet ported from Miller.\n"), (exitCode, output, error));
    }

    [TestMethod]
    public void Terminal_HelpVerbNamingAnUnportedVerb_PrintsTheEarlierUsagesThenAnswersExitTwo()
    {
        FakeMillerSystem system = new();
        system.PortedVerbs.Remove("tail");

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, string.Empty, "help", "verb", "head", "tail", "cat");

        Assert.AreEqual(2, exitCode);
        StringAssert.StartsWith(output, "head\nUsage: mlr head [options]\n");
        Assert.EndsWith("-h|--help  Show this message.\n", output);
        Assert.AreEqual("snip data: verb tail is not yet ported from Miller.\n", error);
    }

    [TestMethod]
    [DataRow("stats1")]
    [DataRow("reshape")]
    [DataRow("join")]
    [DataRow("put")]
    [DataRow("nothing")]
    [DataRow("seqgen")]
    public void Terminal_HelpVerb_PrintsEachFamilysUsage(string verb)
    {
        (int exitCode, string output, _) = FakeMillerSystem.Run("help", "verb", verb);

        Assert.AreEqual(0, exitCode);
        StringAssert.StartsWith(output, $"{verb}\nUsage: mlr {verb} ");
    }
}
