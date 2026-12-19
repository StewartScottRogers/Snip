namespace Snip.Miller.VerbWiring;

[TestClass]
public sealed class DslVerbScannerTests
{
    [TestMethod]
    public void Scan_DoubleDash_IsTakenAsTheExpression()
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run("-n", "put", "--", "end{print 1}");

        Assert.AreEqual((1, string.Empty, "mlr: cannot parse DSL expression.\nmlr: parse error: unexpected EOF (\"\")\n"), (exitCode, output, error));
    }

    [TestMethod]
    public void Scan_Help_PrintsTheUsage()
    {
        (int exitCode, string output, _) = FakeMillerSystem.Run("filter", "-h");

        Assert.AreEqual(0, exitCode);
        StringAssert.StartsWith(output, "Usage: mlr filter [options] {DSL expression}\n");
    }
}
