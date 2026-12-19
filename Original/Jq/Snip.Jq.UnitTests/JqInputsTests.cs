using System.Text;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Reading;
using Snip.Jq.Json.Values;

namespace Snip.Jq;

[TestClass]
public sealed class JqInputsTests
{
    private static readonly JqInputOptions RawLines = new(RawInput: true, Slurp: false, JqParserOptions.None);

    [TestMethod]
    public void Next_StandardInputOnWindows_ReadsInTextModeUpToCtrlZ()
    {
        JqInputs inputs = Inputs([], "a\r\nb\u001ac\nd\n", windows: true, binary: false);

        CollectionAssert.AreEqual(new[] { "a", "b" }, ReadAll(inputs));
    }

    [TestMethod]
    public void Next_StandardInputOnWindowsAfterCtrlZAlone_StopsThere()
    {
        JqInputs inputs = Inputs([], "a\n\u001a\nb\n", windows: true, binary: false);

        CollectionAssert.AreEqual(new[] { "a" }, ReadAll(inputs));
    }

    [TestMethod]
    public void Next_StandardInputOnWindowsWithBinary_ReadsTheBytesAsTheyAre()
    {
        JqInputs inputs = Inputs([], "a\r\nb\u001a\n", windows: true, binary: true);

        CollectionAssert.AreEqual(new[] { "a\r", "b\u001a" }, ReadAll(inputs));
    }

    [TestMethod]
    public void Next_DashAmongFiles_IsStandardInput()
    {
        FakeJqFiles files = new FakeJqFiles().WithFile("f", "x\ny");
        JqInputs inputs = Inputs(["f", "-"], "z\n", windows: false, binary: false, files);

        CollectionAssert.AreEqual(new[] { "x", "yz" }, ReadAll(inputs));
        Assert.AreEqual("<stdin>:1", inputs.Position);
    }

    [TestMethod]
    public void Position_BeforeAnyInput_IsUnknown()
    {
        JqInputs inputs = Inputs([], string.Empty, windows: false, binary: false);

        Assert.AreEqual("<unknown>", inputs.Position);
        Assert.AreSame(JqValue.Null, inputs.CurrentFileName);
    }

    [TestMethod]
    public void TryReadNext_TheEnd_IsFalse()
    {
        JqInputs inputs = Inputs([], "a", windows: false, binary: false);

        Assert.IsTrue(inputs.TryReadNext(out JqValue? first));
        Assert.IsFalse(inputs.TryReadNext(out _));
        Assert.AreEqual("a", ((JqString)first).Value);
    }

    [TestMethod]
    public void TryReadNext_ParseError_ThrowsItAsAJqError()
    {
        JqInputs inputs = new([], new JqInputOptions(false, false, JqParserOptions.None), new StringReader("{"), JqRunner.System(new FakeJqFiles(), false, []), false, _ => { });

        JqError error = Assert.ThrowsExactly<JqError>(() => inputs.TryReadNext(out _));

        Assert.AreEqual("Unfinished JSON term at EOF at line 1, column 1", error.Message);
    }

    [TestMethod]
    public void SplitLines_KeepsEachLineFeed()
    {
        string[] lines = [.. JqInputs.SplitLines("a\n\nb"u8.ToArray()).Select(line => Encoding.UTF8.GetString(line.Span))];

        CollectionAssert.AreEqual(new[] { "a\n", "\n", "b" }, lines);
    }

    private static JqInputs Inputs(string[] files, string standardInput, bool windows, bool binary, FakeJqFiles? disk = null)
    {
        return new JqInputs(files, RawLines, new StringReader(standardInput), JqRunner.System(disk ?? new FakeJqFiles(), windows, []), binary, _ => { });
    }

    private static string[] ReadAll(JqInputs inputs)
    {
        List<string> values = [];
        for (JqReadResult result = inputs.Next(); result.Outcome == JqReadOutcome.Value; result = inputs.Next())
        {
            values.Add(((JqString)result.Value!).Value);
        }

        return [.. values];
    }
}
