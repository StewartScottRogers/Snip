using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>input_filename</c>: jq-1.8.2 gives <c>"a.json"</c> for an input read from a.json, and <c>null</c> under
/// <c>-n</c> before any input is read.
/// </summary>
[TestClass]
public sealed class JqInputFilenameBuiltinTests
{
    [TestMethod]
    public void Invoke_InputFromAFile_GivesItsName()
    {
        FakeProcessHost host = new() { CurrentFileName = new JqString("a.json") };

        string actual = CoreProgramRunner.Run("input_filename", "1", host);

        Assert.AreEqual("\"a.json\"", actual);
    }

    [TestMethod]
    public void Invoke_NoInputFile_GivesNull()
    {
        string actual = CoreProgramRunner.Run("input_filename");

        Assert.AreEqual("null", actual);
    }
}
