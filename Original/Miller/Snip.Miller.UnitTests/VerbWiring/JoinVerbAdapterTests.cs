namespace Snip.Miller.VerbWiring;

[TestClass]
public sealed class JoinVerbAdapterTests
{
    [TestMethod]
    public void Scan_Help_PrintsTheUsage()
    {
        (int exitCode, string output, _) = FakeMillerSystem.Run("join", "--help");

        Assert.AreEqual(0, exitCode);
        StringAssert.StartsWith(output, "Usage: mlr join [options]\nJoins records from specified left file name with records from all file names\n");
    }

    [TestMethod]
    public void Scan_UnknownFlag_GivesMillersMessage()
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run("--icsv", "join", "--nosuch");

        Assert.AreEqual((1, string.Empty, "mlr join: input format option not recognized\n"), (exitCode, output, error));
    }
}
