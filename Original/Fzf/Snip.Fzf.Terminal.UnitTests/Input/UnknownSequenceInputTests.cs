using Snip.Fzf.Terminal.Model;
using static Snip.Fzf.Terminal.UnitTests.Input.InputDecoding;

namespace Snip.Fzf.Terminal.UnitTests.Input;

/// <summary>Sequences fzf does not know, and terminal string replies (OSC, DCS, APC), dropped without losing the next key.</summary>
[TestClass]
public sealed class UnknownSequenceInputTests
{
    [TestMethod]
    public void Decode_UnknownSequenceThenKey_KeepsTheKey()
    {
        // Measured: \033[99~a types a.
        AssertDecodes("\e[99~a", Character("a", 'a'));
    }

    [TestMethod]
    public void Decode_UnknownSequenceThenArrow_KeepsTheArrow()
    {
        AssertDecodes("\e[1;5P\e[A", Key("\e[A", FzfKey.Up));
    }

    [TestMethod]
    [DataRow("\e]11;rgb:0000/0000/0000\u0007a")]
    [DataRow("\e]11;rgb:0000/0000/0000\e\\a")]
    [DataRow("\eP>|xterm(390)\e\\a")]
    [DataRow("\eP!|7E565445\e\\a")]
    [DataRow("\eP1$r0m\e\\a")]
    [DataRow("\eP0+r544e\e\\a")]
    [DataRow("\e_Gi=1;OK\e\\a")]
    public void Decode_TerminalStringReply_IsDroppedWhole(string input)
    {
        AssertDecodes(input, Character("a", 'a'));
    }

    [TestMethod]
    public void Decode_StringReplyEndedByAnotherSequence_DropsOnlyTheReply()
    {
        AssertDecodes("\e]11;x\e[A", Key("\e[A", FzfKey.Up));
    }

    [TestMethod]
    [DataRow("\e]x\u0007", ']')]
    [DataRow("\e];\u0007", ']')]
    [DataRow("\e]12\u0007", ']')]
    [DataRow("\ePx\e\\", 'P')]
    [DataRow("\eP>x\e\\", 'P')]
    [DataRow("\eP2$r\e\\", 'P')]
    [DataRow("\eP1xr\e\\", 'P')]
    [DataRow("\eP1$x\e\\", 'P')]
    [DataRow("\eP1$\e\\", 'P')]
    [DataRow("\e_Gx\e\\", '_')]
    [DataRow("\e_Hi=\e\\", '_')]
    [DataRow("\e_G1=\e\\", '_')]
    [DataRow("\e_Gix\e\\", '_')]
    [DataRow("\eP?|x\e\\", 'P')]
    [DataRow("\eP\e\\", 'P')]
    [DataRow("\e_\e\\", '_')]
    public void Decode_StringThatIsNotAReply_IsAltIntroducerAndTypedText(string input, char introducer)
    {
        List<FzfTerminalEvent> events = DecodeAll(input);

        Assert.AreEqual(Character(input[..2], introducer, FzfKeyModifiers.Alt), events[0]);
    }

    [TestMethod]
    public void Decode_DcsReplyUnterminated_IsAltPAndTypedText()
    {
        List<FzfTerminalEvent> events = DecodeAll("\eP1$r");

        Assert.AreEqual(Character("\eP", 'P', FzfKeyModifiers.Alt), events[0]);
        Assert.HasCount(4, events);
    }

    [TestMethod]
    public void Decode_BellInsideDcs_DoesNotEndIt()
    {
        AssertDecodes("\eP1$r\u0007\e\\a", Character("a", 'a'));
    }

    [TestMethod]
    public void Decode_OscWaitingForItsTerminator_IsAltBracketWhenNothingEndsIt()
    {
        List<FzfTerminalEvent> events = DecodeAll("\e]11;x\e");

        Assert.AreEqual(Character("\e]", ']', FzfKeyModifiers.Alt), events[0]);
    }
}
