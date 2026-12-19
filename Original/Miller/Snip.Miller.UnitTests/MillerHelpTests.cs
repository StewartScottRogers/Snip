namespace Snip.Miller;

[TestClass]
public sealed class MillerHelpTests
{
    [TestMethod]
    [DataRow(new[] { "-L" }, "mlr -L", DisplayName = "-L")]
    [DataRow(new[] { "-f" }, "mlr -f", DisplayName = "-f")]
    [DataRow(new[] { "help", "topics" }, "mlr help topics", DisplayName = "help topics")]
    [DataRow(new[] { "regtest" }, "mlr regtest", DisplayName = "other terminal")]
    [DataRow(new[] { "--icsv", "sec2gmtdate", "a", "in.csv" }, "verb sec2gmtdate", DisplayName = "unported verb")]
    [DataRow(new[] { "--icsv", "cat", "then", "fraction", "-f", "a", "in.csv" }, "verb fraction", DisplayName = "unported verb after then")]
    public void NotYetPorted_UnportedHelpOrVerb_AnswersExitTwo(string[] arguments, string what)
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run(arguments);

        Assert.AreEqual((2, string.Empty, $"snip data: {what} is not yet ported from Miller.\n"), (exitCode, output, error));
    }

    [TestMethod]
    public void Terminal_HelpVerbNamingAnUnportedVerb_PrintsTheEarlierUsagesThenAnswersExitTwo()
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run("help", "verb", "head", "sec2gmtdate", "cat");

        Assert.AreEqual(2, exitCode);
        StringAssert.StartsWith(output, "head\nUsage: mlr head [options]\n");
        Assert.EndsWith("-h|--help  Show this message.\n", output);
        Assert.AreEqual("snip data: verb sec2gmtdate is not yet ported from Miller.\n", error);
    }

    [TestMethod]
    [DataRow("stats1")]
    [DataRow("reshape")]
    [DataRow("join")]
    [DataRow("put")]
    [DataRow("nothing")]
    public void Terminal_HelpVerb_PrintsEachFamilysUsage(string verb)
    {
        (int exitCode, string output, _) = FakeMillerSystem.Run("help", "verb", verb);

        Assert.AreEqual(0, exitCode);
        StringAssert.StartsWith(output, $"{verb}\nUsage: mlr {verb} ");
    }
}
