using Snip.Jq.Evaluator.UnitTests.Engine;

namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>stderr</c>: jq-1.8.2's <c>jq -nc '"a\nb", {"a":1}, 1 | stderr'</c> outputs each value unchanged and writes each
/// to stderr (rendered by <c>JqMessageText.Stderr</c>).
/// </summary>
[TestClass]
public sealed class JqStderrBuiltinTests
{
    [TestMethod]
    public void Invoke_Values_WritesEachAndOutputsIt()
    {
        FakeProcessHost host = new();

        string actual = CoreProgramRunner.Run("\"a\\nb\", {\"a\":1}, 1 | stderr", "null", host);

        Assert.AreEqual("\"a\\nb\"\n{\"a\":1}\n1", actual);
        Assert.AreEqual("\"a\\nb\"|{\"a\":1}|1", string.Join("|", host.Written.Select(JqProgramRunner.Dump)));
    }
}
