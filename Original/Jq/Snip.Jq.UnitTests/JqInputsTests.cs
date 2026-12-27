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
    public void Next_FileOnWindows_ReadsInTextModeEvenWithBinary()
    {
        FakeJqFiles files = new FakeJqFiles().WithFile("f", "a\r\nb\u001ac\n");

        CollectionAssert.AreEqual(new[] { "a", "b" }, ReadAll(Inputs(["f"], string.Empty, windows: true, binary: true, files)));
    }

    /// <summary>The parts a long line is read in never cut a character in two.</summary>
    [TestMethod]
    public void Next_LongStandardInputLine_IsReadWhole()
    {
        string line = new string('a', 4095) + "\ud83d\ude00" + new string('b', 9000);

        CollectionAssert.AreEqual(new[] { line, "c" }, ReadAll(Inputs([], line + "\nc\n", windows: false, binary: false)));
    }

    [TestMethod]
    public void Next_FileThatFailsPartWay_ReportsItAndCountsIt()
    {
        FakeJqFiles files = new FakeJqFiles().WithInputStream("f", new FailingAfterStream("a\n"u8.ToArray()));
        List<string> errors = [];
        using JqInputs inputs = new(["f"], RawLines, new StringReader(string.Empty), JqRunner.System(files, false, []), false, errors.Add);

        CollectionAssert.AreEqual(new[] { "a" }, ReadAll(inputs));
        Assert.AreEqual(1, inputs.Failures);
        CollectionAssert.AreEqual(new[] { "jq: error: Permission denied\n" }, errors);
    }

    /// <summary><c>--stream</c> over a named file takes what it is asked for and no more, so the file is never held whole.</summary>
    [TestMethod]
    public void Run_StreamOfANamedFile_ReadsOnlyAsFarAsAskedAndClosesIt()
    {
        using MemoryStream file = new(Encoding.UTF8.GetBytes("[" + string.Concat(Enumerable.Repeat("1,", 500_000)) + "1]"));
        long read = 0;
        FakeJqFiles files = new FakeJqFiles().WithInputStream("big", new ReadCountingStream(file, count => read += count));

        (int exitCode, string output, string error) = JqRunner.Run(["-nc", "--stream", "first(inputs)", "big"], files: files);

        Assert.AreEqual((0, "[[0],1]\n", string.Empty), (exitCode, output, error));
        Assert.IsLessThanOrEqualTo(65536L, read);
        Assert.IsFalse(file.CanRead);
    }

    /// <summary>jq counts a line when it has read its end, which of a long line comes after its first values.</summary>
    [TestMethod]
    public void Run_ValueEarlyInALongLine_IsOnTheLineBeforeItsEnd()
    {
        FakeJqFiles files = new FakeJqFiles().WithFile("f", "1" + new string(' ', 9000) + "\n2\n");

        (_, string output, _) = JqRunner.Run(["-c", "input_line_number", "f"], files: files);

        Assert.AreEqual("0\n2\n", output);
    }

    private sealed class ReadCountingStream(Stream content, Action<int> counted) : MemoryStream
    {
        public override int Read(byte[] buffer, int offset, int count)
        {
            int read = content.Read(buffer, offset, count);
            counted(read);
            return read;
        }

        protected override void Dispose(bool disposing)
        {
            content.Dispose();
            base.Dispose(disposing);
        }
    }

    private sealed class FailingAfterStream(byte[] content) : MemoryStream(content)
    {
        public override int Read(byte[] buffer, int offset, int count) =>
            Position < Length ? base.Read(buffer, offset, count) : throw new IOException("The device is not ready.");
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
