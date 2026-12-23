using System.Text;
using Snip.Bat.Pager;
using Snip.Bat.Themes.Selection;

namespace Snip.Bat.ColourSchemes;

[TestClass]
public sealed class TerminalColourSchemeDetectorTests
{
    private const string LightAnswer = "\u001b]10;rgb:0000/0000/0000\u001b\\\u001b]11;rgb:ffff/ffff/ffff\u001b\\";
    private const string Attributes = "\u001b[?61;6c";
    private const string Asked = "ask \u001b]10;?\u0007\u001b]11;?\u0007\u001b[c";

    private static readonly string[] AskedAndClosed = ["watch", "raw", Asked, "restore", "unwatch", "close"];

    [TestMethod]
    public void Detect_TerminalAnswers_GivesTheColourSchemeAndAsksOnce()
    {
        FakeBatTerminal terminal = new(LightAnswer[..9], LightAnswer[9..], Attributes);
        TerminalColourSchemeDetector detector = Detector(terminal);

        Assert.AreEqual(ColourScheme.Light, detector.Detect());
        Assert.AreEqual(ColourScheme.Light, detector.Detect());
        CollectionAssert.AreEqual(AskedAndClosed, terminal.Events);
    }

    [TestMethod]
    public void Detect_TerminalNeverAnswers_GivesUpAfterOneSecond()
    {
        FakeBatTerminal terminal = new();

        Assert.IsNull(Detector(terminal).Detect());
        Assert.AreEqual(TimeSpan.FromSeconds(1), terminal.Clock.Elapsed);
        CollectionAssert.AreEqual(AskedAndClosed, terminal.Events);
    }

    [TestMethod]
    public void Detect_UserTypesAtATerminalThatNeverAnswers_WaitsNoLongerAndTypesItAgain()
    {
        FakeBatTerminal terminal = new([.. Enumerable.Repeat("x", 10)]) { Delay = TimeSpan.FromMilliseconds(300) };

        Assert.IsNull(Detector(terminal).Detect());
        Assert.AreEqual(TimeSpan.FromMilliseconds(1200), terminal.Clock.Elapsed);
        CollectionAssert.AreEqual((string[])[.. AskedAndClosed, "type xxxx"], terminal.Events);
    }

    [TestMethod]
    public void Detect_TypedBeforeTheAnswer_GivesTheColourSchemeAndTypesItAgain()
    {
        FakeBatTerminal terminal = new("ls\r" + LightAnswer + Attributes);

        Assert.AreEqual(ColourScheme.Light, Detector(terminal).Detect());
        CollectionAssert.AreEqual((string[])[.. AskedAndClosed, "type ls\r"], terminal.Events);
    }

    [TestMethod]
    public void Detect_InputThatCannotBePutBack_IsLeftUnreadAtATerminalThatNeverAnswers()
    {
        FakeBatTerminal terminal = new("l", "s", "\u001b[A", "\r") { CountsUnread = true, TypedBefore = "make all\r" };

        Assert.IsNull(Detector(terminal).Detect());
        Assert.AreEqual(TimeSpan.FromSeconds(1), terminal.Clock.Elapsed);
        Assert.AreEqual("make all\rls\u001b[A\r", Encoding.UTF8.GetString(terminal.Read(TimeSpan.Zero)));
        CollectionAssert.AreEqual(AskedAndClosed, terminal.Events);
    }

    [TestMethod]
    public void Detect_InputThatCannotBePutBack_IsReadOnceTheTerminalAnswers()
    {
        FakeBatTerminal terminal = new("l", LightAnswer, Attributes[..3], Attributes[3..]) { CountsUnread = true };

        Assert.AreEqual(ColourScheme.Light, Detector(terminal).Detect());
        CollectionAssert.AreEqual((string[])[.. AskedAndClosed, "type l"], terminal.Events);
    }

    [TestMethod]
    public void Detect_ControlC_StopsWaitingAndTypesItAgain()
    {
        FakeBatTerminal terminal = new("\u0003");

        Assert.IsNull(Detector(terminal).Detect());
        Assert.AreEqual(terminal.Delay, terminal.Clock.Elapsed);
        CollectionAssert.AreEqual((string[])[.. AskedAndClosed, "type \u0003"], terminal.Events);
    }

    [TestMethod]
    public void Detect_TerminalGoesAway_RestoresItAndTypesAgainWhatCame()
    {
        FakeBatTerminal terminal = new("a") { ReadFailure = new IOException() };

        Assert.IsNull(Detector(terminal).Detect());
        CollectionAssert.AreEqual((string[])[.. AskedAndClosed, "type a"], terminal.Events);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Detect_NoTerminalToOpen_GivesNull(bool isRefused)
    {
        FakeBatTerminal terminal = new() { OpenFailure = isRefused ? new UnauthorizedAccessException() : new IOException() };

        Assert.IsNull(Detector(terminal).Detect());
        Assert.IsEmpty(terminal.Events);
    }

    [TestMethod]
    public void Detect_ReadingFailsUnexpectedly_StillRestoresTheTerminal()
    {
        FakeBatTerminal terminal = new() { ReadFailure = new InvalidOperationException() };

        Assert.ThrowsExactly<InvalidOperationException>(() => Detector(terminal).Detect());
        CollectionAssert.AreEqual(AskedAndClosed, terminal.Events);
    }

    [TestMethod]
    [DataRow("dumb", true, true, false)]
    [DataRow("screen", true, true, false)]
    [DataRow("screen.xterm-256color", true, true, false)]
    [DataRow("Eterm", true, true, false)]
    [DataRow("screenish", true, true, true)]
    [DataRow("xterm-256color", false, true, true)]
    [DataRow(null, true, true, true)]
    [DataRow(null, false, true, false)]
    [DataRow("xterm-256color", true, false, false)]
    public void Detect_AsksOnlyATerminalThatCanAnswer(string? terminalName, bool windows, bool hasStandardStream, bool asks)
    {
        FakeBatTerminal terminal = new(LightAnswer + Attributes) { HasStandardStream = hasStandardStream };
        BatTestSystem system = new() { Terminal = terminal, Windows = windows };
        if (terminalName is not null)
        {
            system.Variables["TERM"] = terminalName;
        }

        ColourScheme? colourScheme = new TerminalColourSchemeDetector(system.ToSystem(), TextWriter.Null).Detect();

        Assert.AreEqual(asks ? ColourScheme.Light : null, colourScheme);
        Assert.AreEqual(asks, terminal.Events.Contains(Asked));
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ShouldDetect_IsWhetherOutputIsATerminal(bool outputIsTerminal)
    {
        BatTestSystem system = new() { Pagers = new FakePagerProcesses { OutputIsTerminal = outputIsTerminal } };

        Assert.AreEqual(outputIsTerminal, new TerminalColourSchemeDetector(system.ToSystem(), TextWriter.Null).ShouldDetect);
    }

    private static TerminalColourSchemeDetector Detector(FakeBatTerminal terminal) =>
        new(new BatTestSystem { Terminal = terminal, Windows = true }.ToSystem(), TextWriter.Null);
}
