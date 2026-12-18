using Snip.Jq.Evaluator.UnitTests.Engine;

namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>debug</c> and builtin.jq's <c>debug(msgs)</c>: jq-1.8.2's <c>"x" | debug("m1", "m2")</c> writes both messages
/// and outputs <c>"x"</c> once, and <c>[debug(empty)]</c> writes nothing and gives <c>[null]</c>.
/// </summary>
[TestClass]
public sealed class JqDebugBuiltinTests
{
    [TestMethod]
    public void Invoke_Input_WritesItAndOutputsIt()
    {
        FakeProcessHost host = new();

        string actual = CoreProgramRunner.Run("1 | debug, ({\"a\":[1,\"é\"]} | debug) | empty", "null", host);

        Assert.AreEqual(string.Empty, actual);
        Assert.AreEqual("1|{\"a\":[1,\"é\"]}", string.Join("|", host.Debugged.Select(JqProgramRunner.Dump)));
    }

    [TestMethod]
    public void DebugWithMessages_SeveralMessages_WritesEachThenOutputsTheInputOnce()
    {
        FakeProcessHost host = new();

        string actual = CoreProgramRunner.Run("debug(\"m1\", \"m2\")", "\"x\"", host);

        Assert.AreEqual("\"x\"", actual);
        Assert.AreEqual("\"m1\"|\"m2\"", string.Join("|", host.Debugged.Select(JqProgramRunner.Dump)));
    }

    [TestMethod]
    public void DebugWithMessages_NoMessage_OutputsTheInput()
    {
        FakeProcessHost host = new();

        string actual = CoreProgramRunner.Run("[debug(empty)]", "null", host);

        Assert.AreEqual("[null]", actual);
        Assert.IsEmpty(host.Debugged);
    }

    [TestMethod]
    public void DebugWithMessages_InPathMode_KeepsThePath()
    {
        string actual = CoreProgramRunner.Run("[path(debug(1))]");

        Assert.AreEqual("[[]]", actual);
    }

    [TestMethod]
    public void DebugWithMessages_NoDebugBuiltinRegistered_IsAJqError()
    {
        string actual = JqProgramRunner.Run("debug(1)");

        Assert.AreEqual(": debug/0 is not defined", actual);
    }
}
