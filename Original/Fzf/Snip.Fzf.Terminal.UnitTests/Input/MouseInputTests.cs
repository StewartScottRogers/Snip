using Snip.Fzf.Terminal.Model;
using static Snip.Fzf.Terminal.UnitTests.Input.InputDecoding;

namespace Snip.Fzf.Terminal.UnitTests.Input;

/// <summary>SGR mouse reports, <c>ESC[&lt;b;x;yM</c> and <c>...m</c>, with rows and columns from zero.</summary>
[TestClass]
public sealed class MouseInputTests
{
    [TestMethod]
    [DataRow("\e[<0;3;1M", FzfMouseButton.Left, true)]
    [DataRow("\e[<0;3;1m", FzfMouseButton.Left, false)]
    [DataRow("\e[<1;3;1M", FzfMouseButton.Middle, true)]
    [DataRow("\e[<2;3;1M", FzfMouseButton.Right, true)]
    [DataRow("\e[<3;3;1M", FzfMouseButton.None, true)]
    [DataRow("\e[<32;3;1M", FzfMouseButton.Left, true)]
    [DataRow("\e[<35;3;1M", FzfMouseButton.None, true)]
    [DataRow("\e[<64;3;1M", FzfMouseButton.ScrollUp, true)]
    [DataRow("\e[<65;3;1M", FzfMouseButton.ScrollDown, true)]
    [DataRow("\e[<66;3;1M", FzfMouseButton.None, true)]
    [DataRow("\e[<67;3;1M", FzfMouseButton.None, true)]
    public void Decode_MouseReport_IsTheButtonAtTheCell(string input, FzfMouseButton button, bool isPressed)
    {
        AssertDecodes(input, new FzfMouseEvent(0, 2, button, isPressed, false, FzfKeyModifiers.None));
    }

    [TestMethod]
    [DataRow("\e[<4;10;20M", FzfMouseButton.Left, FzfKeyModifiers.Shift)]
    [DataRow("\e[<8;10;20M", FzfMouseButton.Left, FzfKeyModifiers.Alt)]
    [DataRow("\e[<16;10;20M", FzfMouseButton.Left, FzfKeyModifiers.Ctrl)]
    [DataRow("\e[<30;10;20M", FzfMouseButton.Right, FzfKeyModifiers.Ctrl | FzfKeyModifiers.Alt | FzfKeyModifiers.Shift)]
    [DataRow("\e[<68;10;20M", FzfMouseButton.ScrollUp, FzfKeyModifiers.Shift)]
    [DataRow("\e[<69;10;20M", FzfMouseButton.ScrollDown, FzfKeyModifiers.Shift)]
    public void Decode_MouseReportWithModifiers_CarriesThem(string input, FzfMouseButton button, FzfKeyModifiers modifiers)
    {
        AssertDecodes(input, new FzfMouseEvent(19, 9, button, true, false, modifiers));
    }

    [TestMethod]
    public void Decode_MouseReportSplitAcrossTwoReads_IsOneEvent()
    {
        AssertDecodes(["\e[<0;12", ";7M"], new FzfMouseEvent(6, 11, FzfMouseButton.Left, true, false, FzfKeyModifiers.None));
    }

    [TestMethod]
    public void Decode_MouseReportThenKey_IsBoth()
    {
        AssertDecodes("\e[<0;1;1Mq", new FzfMouseEvent(0, 0, FzfMouseButton.Left, true, false, FzfKeyModifiers.None), Character("q", 'q'));
    }

    [TestMethod]
    [DataRow("\e[<0;0;1Mq")]
    [DataRow("\e[<0;1;0Mq")]
    [DataRow("\e[<:;1;1Mq")]
    [DataRow("\e[<0;1;1;1Mq")]
    [DataRow("\e[<0;11111Mq")]
    [DataRow("\e[<0;1;1Xq")]
    [DataRow("\e[<-1;1;1Mq")]
    public void Decode_MalformedMouseReport_IsDroppedAndKeepsTheNextKey(string input)
    {
        AssertDecodes(input, Character("q", 'q'));
    }

    [TestMethod]
    public void Decode_SignedNumbers_ReadAsGoReadsThem()
    {
        AssertDecodes("\e[<+0;+2;1M", new FzfMouseEvent(0, 1, FzfMouseButton.Left, true, false, FzfKeyModifiers.None));
    }

    [TestMethod]
    public void Decode_ShortMouseReport_IsDroppedWithItsFrame()
    {
        AssertDecodes("\e[<0;1Mq", Character("q", 'q'));
    }
}
