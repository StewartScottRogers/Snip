using Snip.Fzf.Terminal.Model;
using static Snip.Fzf.Terminal.UnitTests.Input.InputDecoding;

namespace Snip.Fzf.Terminal.UnitTests.Input;

/// <summary>Cursor position reports, <c>ESC[row;colR</c>, with rows and columns from zero, and fzf's other startup reply.</summary>
[TestClass]
public sealed class CursorReportInputTests
{
    [TestMethod]
    public void Decode_CursorPositionReport_IsTheCellFromZeroThenTheNextKey()
    {
        // Measured: \033[12;34Ra types only a (fzf takes the report, not a key).
        AssertDecodes("\e[12;34Ra", new FzfCursorPositionEvent(11, 33), Character("a", 'a'));
    }

    [TestMethod]
    public void Decode_ModifiedF3_IsReadAsACursorReportAsFzfDoes()
    {
        // Measured: \033[1;5Ra types only a.
        AssertDecodes("\e[1;5R", new FzfCursorPositionEvent(0, 4));
    }

    [TestMethod]
    public void Decode_CursorReportSplitAcrossTwoReads_IsOneEvent()
    {
        AssertDecodes(["\e[40;", "1R"], new FzfCursorPositionEvent(39, 0));
    }

    [TestMethod]
    [DataRow("\e[0;5Ra")]
    [DataRow("\e[5;0Ra")]
    [DataRow("\e[99999999999;1Ra")]
    public void Decode_ReportOutsideTheScreen_IsDropped(string input)
    {
        AssertDecodes(input, Character("a", 'a'));
    }

    [TestMethod]
    [DataRow("\e[12;Ra")]
    [DataRow("\e[;5Ra")]
    [DataRow("\e[12;5Sa")]
    [DataRow("\e[12:5Ra")]
    public void Decode_AlmostACursorReport_IsDroppedAsAnUnknownSequence(string input)
    {
        AssertDecodes(input, Character("a", 'a'));
    }

    [TestMethod]
    [DataRow("\e[?2004;0$ya")]
    [DataRow("\e[?2004;1$ya")]
    [DataRow("\e[?2004;4$ya")]
    public void Decode_BracketedPasteModeReport_IsDropped(string input)
    {
        AssertDecodes(input, Character("a", 'a'));
    }

    [TestMethod]
    [DataRow("\e[?2004;5$ya")]
    [DataRow("\e[?2004;1$xa")]
    [DataRow("\e[?2004;1#ya")]
    public void Decode_AlmostAPasteModeReport_IsDroppedAsAnUnknownSequence(string input)
    {
        AssertDecodes(input, Character("a", 'a'));
    }
}
