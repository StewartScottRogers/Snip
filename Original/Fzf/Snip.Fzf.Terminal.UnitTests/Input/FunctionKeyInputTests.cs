using Snip.Fzf.Terminal.Model;
using static Snip.Fzf.Terminal.UnitTests.Input.InputDecoding;

namespace Snip.Fzf.Terminal.UnitTests.Input;

/// <summary>F1 to F12 in their SS3 and CSI forms (measured on fzf 0.76.0), and modified function keys, which fzf 0.76.0 drops.</summary>
[TestClass]
public sealed class FunctionKeyInputTests
{
    [TestMethod]
    [DataRow("\eOP", FzfKey.F1)]
    [DataRow("\eOQ", FzfKey.F2)]
    [DataRow("\eOR", FzfKey.F3)]
    [DataRow("\eOS", FzfKey.F4)]
    [DataRow("\e[P", FzfKey.F1)]
    [DataRow("\e[11~", FzfKey.F1)]
    [DataRow("\e[12~", FzfKey.F2)]
    [DataRow("\e[13~", FzfKey.F3)]
    [DataRow("\e[14~", FzfKey.F4)]
    [DataRow("\e[15~", FzfKey.F5)]
    [DataRow("\e[17~", FzfKey.F6)]
    [DataRow("\e[18~", FzfKey.F7)]
    [DataRow("\e[19~", FzfKey.F8)]
    [DataRow("\e[20~", FzfKey.F9)]
    [DataRow("\e[21~", FzfKey.F10)]
    [DataRow("\e[23~", FzfKey.F11)]
    [DataRow("\e[24~", FzfKey.F12)]
    public void Decode_FunctionKeySequence_IsItsKey(string input, FzfKey key)
    {
        AssertDecodes(input, Key(input, key));
    }

    [TestMethod]
    [DataRow("\e[1;5Pa")]
    [DataRow("\e[15;5~a")]
    [DataRow("\e[11;2~a")]
    [DataRow("\e[24;5~a")]
    [DataRow("\e[22~a")]
    [DataRow("\e[16~a")]
    public void Decode_FunctionKeyFzfDoesNotKnow_IsDroppedAndKeepsTheNextKey(string input)
    {
        // Measured: \033[1;5P (ctrl-f1) and \033[15;5~ (ctrl-f5) log nothing; the a after them is typed.
        AssertDecodes(input, Character("a", 'a'));
    }

    [TestMethod]
    public void Decode_FunctionKeyWithoutItsTilde_IsDropped()
    {
        AssertDecodes("\e[15xq", Character("q", 'q'));
    }

    [TestMethod]
    public void Decode_TwentiesWithoutItsTilde_IsDroppedWithTheFrame()
    {
        AssertDecodes("\e[2xa", Character("a", 'a'));
    }

    [TestMethod]
    public void Decode_UnknownTwentiesKey_IsDropped()
    {
        AssertDecodes("\e[25~a", Character("a", 'a'));
    }

    [TestMethod]
    [DataRow("\e[205~a")]
    [DataRow("\e[200xa")]
    [DataRow("\e[2;~a")]
    public void Decode_AlmostAPasteBracket_IsDropped(string input)
    {
        AssertDecodes(input, Character("a", 'a'));
    }

    [TestMethod]
    public void Decode_FourByteTwentiesWithoutItsTilde_IsDropped()
    {
        Assert.IsEmpty(DecodeAll("\e[2x"));
    }
}
