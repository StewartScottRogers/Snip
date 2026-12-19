namespace Snip.Miller.VerbWiring;

[TestClass]
public sealed class StatsVerbAdapterTests
{
    [TestMethod]
    public void Scan_Help_PrintsTheUsage()
    {
        (int exitCode, string output, _) = FakeMillerSystem.Run("stats1", "--help");

        Assert.AreEqual(0, exitCode);
        StringAssert.StartsWith(output, "Usage: mlr stats1 [options]\nComputes univariate statistics for one or more given fields, accumulated across\n");
    }

    [TestMethod]
    [DataRow("-a", "sum", "mlr stats1: -f option is required\n", DisplayName = "missing -f")]
    [DataRow("-q", "x", "mlr stats1: option \"-q\" not recognized\n", DisplayName = "unknown flag")]
    public void Scan_BadArguments_GivesMillersMessage(string flag, string value, string expected)
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run(value == "x" ? ["--icsv", "stats1", flag] : ["--icsv", "stats1", flag, value]);

        Assert.AreEqual((1, string.Empty, expected), (exitCode, output, error));
    }
}
