using Snip.Fzf.Terminal.Model;
using static Snip.Fzf.Terminal.UnitTests.Input.InputDecoding;

namespace Snip.Fzf.Terminal.UnitTests.Input;

/// <summary>Bracketed paste mode reports, <c>ESC[?2004;Ps$y</c>, and what is not quite one, which never reaches the query (ADR-0231).</summary>
[TestClass]
public sealed class PasteModeReportInputTests
{
    [TestMethod]
    [DataRow("\e[?2004;0$y", 0, false)]
    [DataRow("\e[?2004;1$y", 1, true)]
    [DataRow("\e[?2004;2$y", 2, false)]
    [DataRow("\e[?2004;3$y", 3, true)]
    [DataRow("\e[?2004;4$y", 4, false)]
    public void Decode_PasteModeReport_IsItsSettingThenTheNextKey(string report, int setting, bool isOn)
    {
        FzfPasteModeReportEvent expected = new(setting);

        AssertDecodes(report + "a", expected, Character("a", 'a'));
        Assert.AreEqual(isOn, expected.IsOn);
    }

    [TestMethod]
    [DataRow("\e[?2004;1", "$y")]
    [DataRow("\e[?20", "04;1$y")]
    public void Decode_ReportSplitByAPause_IsOneEvent(string first, string second)
    {
        // Measured: ESC[?2004;1, 400 ms, $y leaves paste mode on at exit.
        CollectionAssert.AreEqual(new FzfTerminalEvent[] { new FzfPasteModeReportEvent(1) }, DecodeWithPauses(first, second));
    }

    [TestMethod]
    [DataRow("\e[?2004;5$y")]
    [DataRow("\e[?2004;11$y")]
    [DataRow("\e[?2004;1$x")]
    [DataRow("\e[?2004;1#y")]
    [DataRow("\e[?2004;y")]
    [DataRow("\e[?2026;1$y")]
    public void Decode_AlmostAPasteModeReport_IsDroppedWhole(string input)
    {
        AssertDecodes(input + "a", Character("a", 'a'));
    }

    [TestMethod]
    [DataRow("\e[?2004;1")]
    [DataRow("\e[?2004;")]
    [DataRow("\e[?2")]
    public void Decode_ReportBrokenOffByAnotherReply_IsDroppedAndTheOtherReplyKept(string broken)
    {
        // Measured: fzf types ?2004;1 into the query here.
        AssertDecodes(broken + "\e[4;1R", new FzfCursorPositionEvent(3, 0));
    }

    [TestMethod]
    public void Decode_ReportBrokenOffThenKeyLater_KeepsTheKey()
    {
        CollectionAssert.AreEqual(new FzfTerminalEvent[] { Character("a", 'a') }, DecodeWithPauses("\e[?2004;1", "a"));
    }

    [TestMethod]
    [DataRow("\r")]
    [DataRow("$x\r")]
    public void Decode_EndlessReport_TypesNothingAndKeepsTheKeyAfterIt(string ending)
    {
        string[] reads = ["\e[?2004;", .. Enumerable.Repeat(new string('1', 1000), 20), ending];

        AssertDecodes(reads, Key("\r", FzfKey.Enter));
    }

    [TestMethod]
    public void Decode_EndlessReportEndedAsAReport_IsNotTakenForOne()
    {
        AssertDecodes(["\e[?2004;" + new string('1', 5000), "$y", "a"], Character("a", 'a'));
    }

    [TestMethod]
    public void Decode_AltBracketAndQuestionMark_AreStillKeys()
    {
        AssertDecodes("\e[?", Character("\e[", '[', FzfKeyModifiers.Alt), Character("?", '?'));
    }

    private static List<FzfTerminalEvent> DecodeWithPauses(params string[] reads)
    {
        InputDecoding decoding = new();
        List<FzfTerminalEvent> events = [];
        foreach (string read in reads)
        {
            events.AddRange(decoding.Decoder.Decode(Bytes(read)));
            decoding.Clock.Advance(LongPause);
            events.AddRange(decoding.Decoder.DecodeExpired());
        }

        return events;
    }
}
