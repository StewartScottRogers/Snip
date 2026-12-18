using Snip.Fzf.Terminal.Model;
using static Snip.Fzf.Terminal.UnitTests.Input.InputDecoding;

namespace Snip.Fzf.Terminal.UnitTests.Input;

/// <summary>Arrows, Home, End, Insert, Delete, the page keys and Shift-Tab in their CSI, SS3 and rxvt forms (measured on fzf 0.76.0).</summary>
[TestClass]
public sealed class NavigationKeyInputTests
{
    [TestMethod]
    [DataRow("\e[A", FzfKey.Up)]
    [DataRow("\e[B", FzfKey.Down)]
    [DataRow("\e[C", FzfKey.Right)]
    [DataRow("\e[D", FzfKey.Left)]
    [DataRow("\e[H", FzfKey.Home)]
    [DataRow("\e[F", FzfKey.End)]
    [DataRow("\eOA", FzfKey.Up)]
    [DataRow("\eOB", FzfKey.Down)]
    [DataRow("\eOC", FzfKey.Right)]
    [DataRow("\eOD", FzfKey.Left)]
    [DataRow("\eOH", FzfKey.Home)]
    [DataRow("\eOF", FzfKey.End)]
    [DataRow("\e[2~", FzfKey.Insert)]
    [DataRow("\e[3~", FzfKey.Delete)]
    [DataRow("\e[5~", FzfKey.PageUp)]
    [DataRow("\e[6~", FzfKey.PageDown)]
    [DataRow("\e[1~", FzfKey.Home)]
    [DataRow("\e[4~", FzfKey.End)]
    [DataRow("\e[7~", FzfKey.Home)]
    [DataRow("\e[8~", FzfKey.End)]
    [DataRow("\e[7$", FzfKey.Home)]
    [DataRow("\e[8^", FzfKey.End)]
    [DataRow("\e[4@", FzfKey.End)]
    public void Decode_NavigationSequence_IsItsKey(string input, FzfKey key)
    {
        AssertDecodes(input, Key(input, key));
    }

    [TestMethod]
    [DataRow("\e[Z")]
    [DataRow("\eOZ")]
    public void Decode_BackTab_IsShiftTab(string input)
    {
        AssertDecodes(input, Key(input, FzfKey.Tab, FzfKeyModifiers.Shift));
    }

    [TestMethod]
    public void Decode_SeveralKeysInOneRead_IsOneEventEach()
    {
        AssertDecodes("\e[A\e[B\e[3~x", Key("\e[A", FzfKey.Up), Key("\e[B", FzfKey.Down), Key("\e[3~", FzfKey.Delete), Character("x", 'x'));
    }

    [TestMethod]
    public void Decode_ArrowSplitAcrossTwoReads_IsOneKey()
    {
        AssertDecodes(["\e[", "A"], Key("\e[A", FzfKey.Up));
    }

    [TestMethod]
    [DataRow("\e[2$a")]
    [DataRow("\e[3^a")]
    public void Decode_RxvtSequenceFzfDoesNotKnow_IsDroppedAndKeepsTheNextKey(string input)
    {
        // Measured: \033[2$ and \033[3^ log nothing; the a after them is typed.
        AssertDecodes(input, Character("a", 'a'));
    }

    [TestMethod]
    public void Decode_DigitThatCannotContinueTheSequence_IsAltBracketThenKeys()
    {
        AssertDecodes("\e[1\r", Character("\e[", '[', FzfKeyModifiers.Alt), Character("1", '1'), Key("\r", FzfKey.Enter));
    }

    [TestMethod]
    public void Decode_ShortUnknownSequence_IsAltBracketAndTypedText()
    {
        AssertDecodes("\e[x", Character("\e[", '[', FzfKeyModifiers.Alt), Character("x", 'x'));
    }

    [TestMethod]
    public void Decode_RxvtDigitWithAnotherFinalByte_IsAltBracketAndTypedText()
    {
        AssertDecodes("\e[7x", Character("\e[", '[', FzfKeyModifiers.Alt), Character("7", '7'), Character("x", 'x'));
    }
}
