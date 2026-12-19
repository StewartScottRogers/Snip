namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>input_line_number</c>: jq-1.8.2 gives 1 and then 2 for the two values of a file holding <c>1 LF 2 LF</c>, and
/// 0 under <c>-n</c> before any input is read.
/// </summary>
[TestClass]
public sealed class JqInputLineNumberBuiltinTests
{
    [TestMethod]
    [DataRow(0, "0")]
    [DataRow(2, "2")]
    public void Invoke_HostLine_GivesIt(int line, string expected)
    {
        FakeProcessHost host = new() { CurrentLine = line };

        string actual = CoreProgramRunner.Run("input_line_number", "null", host);

        Assert.AreEqual(expected, actual);
    }
}
