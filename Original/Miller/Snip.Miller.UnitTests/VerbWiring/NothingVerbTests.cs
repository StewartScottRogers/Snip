namespace Snip.Miller.VerbWiring;

[TestClass]
public sealed class NothingVerbTests
{
    [TestMethod]
    [DataRow(new[] { "--icsv", "nothing" }, DisplayName = "last argument")]
    [DataRow(new[] { "--icsv", "nothing", "--", "in.csv" }, DisplayName = "before --")]
    [DataRow(new[] { "--icsv", "nothing", "in.csv" }, DisplayName = "before a file")]
    public void Scan_NoFlags_DropsEveryRecord(string[] arguments)
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run(arguments);

        Assert.AreEqual((0, string.Empty, string.Empty), (exitCode, output, error));
    }

    [TestMethod]
    public void Scan_Help_PrintsTheUsage()
    {
        (int exitCode, string output, _) = FakeMillerSystem.Run("nothing", "--help");

        Assert.AreEqual((0, new NothingVerb().Usage), (exitCode, output));
    }
}
