namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>halt</c>: jq-1.8.2's <c>jq -n '1, halt, 2'</c> outputs 1, writes nothing to stderr and exits 0.
/// </summary>
[TestClass]
public sealed class JqHaltBuiltinTests
{
    [TestMethod]
    public void Invoke_AfterAnOutput_StopsWithExitCodeZeroAndNoMessage()
    {
        (string outputs, int exitCode, string stderr) = HaltRunner.Run("1, halt, 2");

        Assert.AreEqual("1", outputs);
        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, stderr);
    }
}
