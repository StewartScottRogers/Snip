using Snip.Command.Abstractions;

namespace Snip.Gdu;

[TestClass]
public sealed class GduExitTests
{
    [TestMethod]
    public void Failure_Message_PrintsGdusErrorLineAndReturnsOne()
    {
        using StringWriter error = new();

        int exitCode = GduExit.Failure(new SnipInvocation([], TextReader.Null, TextWriter.Null, error, CancellationToken.None), "boom");

        Assert.AreEqual(GduExit.Error, exitCode);
        Assert.AreEqual("Error: boom\n", error.ToString());
    }
}
