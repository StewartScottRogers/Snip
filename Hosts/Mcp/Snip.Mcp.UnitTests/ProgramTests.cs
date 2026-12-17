namespace Snip.Mcp;

[TestClass]
public sealed class ProgramTests
{
    [TestMethod]
    public void Main_BeforeTheServerIsWritten_SaysSoAndReturnsUsageError()
    {
        int exitCode = Program.Main([]);

        Assert.AreEqual(2, exitCode);
    }
}
