using System.Text;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.UnitTests.Model;

[TestClass]
public sealed class FzfKeyEventTests
{
    private static readonly FzfKeyEvent CtrlA = new(FzfKey.Character, FzfKeyModifiers.Ctrl, new Rune('a'), [0x01]);

    [TestMethod]
    public void Equals_SameKeyModifiersCharacterAndBytes_AreEqual()
    {
        FzfKeyEvent other = new(FzfKey.Character, FzfKeyModifiers.Ctrl, new Rune('a'), new List<byte> { 0x01 });

        Assert.AreEqual(CtrlA, other);
        Assert.AreEqual(CtrlA.GetHashCode(), other.GetHashCode());
        Assert.AreEqual<FzfTerminalEvent>(CtrlA, other);
    }

    [TestMethod]
    public void Equals_Null_IsFalse()
    {
        Assert.IsFalse(CtrlA.Equals(null));
    }

    [TestMethod]
    public void Equals_DifferentKey_Differ()
    {
        Assert.AreNotEqual(CtrlA, CtrlA with { Key = FzfKey.Space });
    }

    [TestMethod]
    public void Equals_DifferentModifiers_Differ()
    {
        Assert.AreNotEqual(CtrlA, CtrlA with { Modifiers = FzfKeyModifiers.Ctrl | FzfKeyModifiers.Alt });
    }

    [TestMethod]
    public void Equals_DifferentCharacter_Differ()
    {
        Assert.AreNotEqual(CtrlA, CtrlA with { Character = new Rune('b') });
    }

    [TestMethod]
    public void Equals_DifferentBytes_Differ()
    {
        Assert.AreNotEqual(CtrlA, CtrlA with { Bytes = [0x1b, 0x01] });
    }

    [TestMethod]
    public void Equals_OtherEventCases_CompareByValue()
    {
        Assert.AreEqual(new FzfMouseEvent(2, 3, FzfMouseButton.Left, true, false, FzfKeyModifiers.Shift), new FzfMouseEvent(2, 3, FzfMouseButton.Left, true, false, FzfKeyModifiers.Shift));
        Assert.AreEqual(new FzfResizeEvent(new TerminalSize(80, 24)), new FzfResizeEvent(new TerminalSize(80, 24)));
        Assert.AreEqual(new FzfCursorPositionEvent(4, 0), new FzfCursorPositionEvent(4, 0));
        Assert.AreEqual(new FzfPasteEvent("a\nb"), new FzfPasteEvent("a\nb"));
        Assert.AreNotEqual<FzfTerminalEvent>(new FzfPasteEvent("a"), new FzfCursorPositionEvent(0, 0));
    }
}
