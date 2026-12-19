namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>halt_error</c>: jq-1.8.2 exits 5, writing a string as it is (<c>"bye\n"</c> gives <c>bye</c> LF) and any other
/// value as compact JSON and a newline.
/// </summary>
[TestClass]
public sealed class JqHaltErrorDefaultBuiltinTests
{
    [TestMethod]
    [DataRow("\"bye\\n\"", "bye\n")]
    [DataRow("{\"a\":1}", "{\"a\":1}\n")]
    public void Invoke_Input_StopsWithExitCodeFive(string input, string expected)
    {
        (_, int exitCode, string stderr) = HaltRunner.Run("halt_error", input);

        Assert.AreEqual(5, exitCode);
        Assert.AreEqual(expected, stderr);
    }
}
