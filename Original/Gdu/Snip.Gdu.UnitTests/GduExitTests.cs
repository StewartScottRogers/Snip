using Snip.Command.Abstractions;

namespace Snip.Gdu;

[TestClass]
public sealed class GduExitTests
{
    [TestMethod]
    [DataRow(false, "Error: a\u001b\nb\n  c\n")]
    [DataRow(true, "Error: a\\x1b\\nb\n  c\n")]
    public void Failure_Lines_PrintsGdusErrorAndReturnsOne(bool errorIsTerminal, string expected)
    {
        using StringWriter error = new();
        GduEnvironment environment = new GduTestMachine { ErrorIsTerminal = errorIsTerminal }.Environment();

        int exitCode = GduExit.Failure(environment, new SnipInvocation([], TextReader.Null, TextWriter.Null, error, CancellationToken.None), "a\u001b\nb", "  c");

        Assert.AreEqual(GduExit.Error, exitCode);
        Assert.AreEqual(expected, error.ToString());
    }
}
