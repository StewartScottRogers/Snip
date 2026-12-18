using Snip.Fzf.Terminal.Model;
using static Snip.Fzf.Terminal.UnitTests.Input.InputDecoding;

namespace Snip.Fzf.Terminal.UnitTests.Input;

/// <summary>The <c>;2</c> to <c>;8</c> modifier suffixes and the two-digit ones (iTerm2, Kitty), as measured on fzf 0.76.0.</summary>
[TestClass]
public sealed class ModifierInputTests
{
    private const FzfKeyModifiers Shift = FzfKeyModifiers.Shift;
    private const FzfKeyModifiers Alt = FzfKeyModifiers.Alt;
    private const FzfKeyModifiers Ctrl = FzfKeyModifiers.Ctrl;

    [TestMethod]
    [DataRow("\e[1;1A", FzfKeyModifiers.None)]
    [DataRow("\e[1;2A", Shift)]
    [DataRow("\e[1;3A", Alt)]
    [DataRow("\e[1;4A", Alt | Shift)]
    [DataRow("\e[1;5A", Ctrl)]
    [DataRow("\e[1;6A", Ctrl | Shift)]
    [DataRow("\e[1;7A", Ctrl | Alt)]
    [DataRow("\e[1;8A", Ctrl | Alt | Shift)]
    [DataRow("\e[1;9A", Alt)]
    [DataRow("\e[1;10A", Alt | Shift)]
    [DataRow("\e[1;11A", Alt)]
    [DataRow("\e[1;12A", Alt | Shift)]
    [DataRow("\e[1;13A", Ctrl | Alt)]
    [DataRow("\e[1;14A", Ctrl | Alt | Shift)]
    [DataRow("\e[1;15A", Ctrl | Alt)]
    [DataRow("\e[1;16A", Ctrl | Alt | Shift)]
    [DataRow("\eO1;5A", Ctrl)]
    public void Decode_ModifiedUp_IsUpWithTheModifiers(string input, FzfKeyModifiers modifiers)
    {
        AssertDecodes(input, Key(input, FzfKey.Up, modifiers));
    }

    [TestMethod]
    [DataRow("\e[1;2B", FzfKey.Down, Shift)]
    [DataRow("\e[1;5C", FzfKey.Right, Ctrl)]
    [DataRow("\e[1;3D", FzfKey.Left, Alt)]
    [DataRow("\e[1;2H", FzfKey.Home, Shift)]
    [DataRow("\e[1;3H", FzfKey.Home, Alt)]
    [DataRow("\e[1;5H", FzfKey.Home, Ctrl)]
    [DataRow("\e[1;8F", FzfKey.End, Ctrl | Alt | Shift)]
    [DataRow("\e[1;14D", FzfKey.Left, Ctrl | Alt | Shift)]
    public void Decode_ModifiedArrowHomeOrEnd_IsTheKeyWithTheModifiers(string input, FzfKey key, FzfKeyModifiers modifiers)
    {
        // Measured: \033[1;2H shift-home, \033[1;3H alt-home, \033[1;5H ctrl-home, \033[1;8F ctrl-alt-shift-end,
        // \033[1;5C ctrl-right, \033[1;3D alt-left.
        AssertDecodes(input, Key(input, key, modifiers));
    }

    [TestMethod]
    [DataRow("\e[3;2~", FzfKey.Delete, Shift)]
    [DataRow("\e[3;3~", FzfKey.Delete, Alt)]
    [DataRow("\e[3;4~", FzfKey.Delete, Alt | Shift)]
    [DataRow("\e[3;5~", FzfKey.Delete, Ctrl)]
    [DataRow("\e[3;6~", FzfKey.Delete, Ctrl | Shift)]
    [DataRow("\e[3;7~", FzfKey.Delete, Ctrl | Alt)]
    [DataRow("\e[3;8~", FzfKey.Delete, Ctrl | Alt | Shift)]
    [DataRow("\e[3;9~", FzfKey.Delete, Alt)]
    [DataRow("\e[3;10~", FzfKey.Delete, Alt | Shift)]
    [DataRow("\e[3;11~", FzfKey.Delete, Alt)]
    [DataRow("\e[3;12~", FzfKey.Delete, Alt | Shift)]
    [DataRow("\e[3;13~", FzfKey.Delete, Ctrl | Alt)]
    [DataRow("\e[3;14~", FzfKey.Delete, Ctrl | Alt | Shift)]
    [DataRow("\e[3;15~", FzfKey.Delete, Ctrl | Alt)]
    [DataRow("\e[3;16~", FzfKey.Delete, Ctrl | Alt | Shift)]
    [DataRow("\e[5;2~", FzfKey.PageUp, Shift)]
    [DataRow("\e[5;7~", FzfKey.PageUp, Ctrl | Alt)]
    [DataRow("\e[5;13~", FzfKey.PageUp, Ctrl | Alt)]
    [DataRow("\e[6;4~", FzfKey.PageDown, Alt | Shift)]
    [DataRow("\e[6;5~", FzfKey.PageDown, Ctrl)]
    [DataRow("\e[6;14~", FzfKey.PageDown, Ctrl | Alt | Shift)]
    public void Decode_ModifiedTildeKey_IsTheKeyWithTheModifiers(string input, FzfKey key, FzfKeyModifiers modifiers)
    {
        // Measured: \033[3;10~ alt-shift-delete, \033[3;13~ ctrl-alt-delete, \033[6;14~ ctrl-alt-shift-page-down.
        AssertDecodes(input, Key(input, key, modifiers));
    }

    [TestMethod]
    public void Decode_ModifiedKeySplitAcrossTwoReads_IsOneKey()
    {
        // Measured: \033[1; then 5A, 50 ms or 400 ms later, logs ctrl-up.
        AssertDecodes(["\e[1;", "5A"], Key("\e[1;5A", FzfKey.Up, Ctrl));
    }

    [TestMethod]
    public void Decode_ModifiedKeySplitAfterTheWaitRunsOut_IsStillOneKey()
    {
        InputDecoding decoding = new();
        decoding.Decoder.Decode(Bytes("\e[1;"));
        decoding.Clock.Advance(LongPause);
        decoding.Decoder.DecodeExpired();

        IReadOnlyList<FzfTerminalEvent> events = decoding.Decoder.Decode(Bytes("5A"));

        CollectionAssert.AreEqual(new FzfTerminalEvent[] { Key("\e[1;5A", FzfKey.Up, Ctrl) }, events.ToList());
    }

    [TestMethod]
    [DataRow("\e[1;17Aa")]
    [DataRow("\e[1;5Xa")]
    [DataRow("\e[1;0Aa")]
    [DataRow("\e[3;1~a")]
    [DataRow("\e[3;17~a")]
    [DataRow("\e[3;0~a")]
    [DataRow("\e[5;1~a")]
    [DataRow("\e[2;5~a")]
    [DataRow("\e[99~a")]
    [DataRow("\e[70;5ua")]
    public void Decode_UnknownModifiedSequence_IsDroppedAndKeepsTheNextKey(string input)
    {
        // Measured: \033[99~a types only a.
        AssertDecodes(input, Character("a", 'a'));
    }

    [TestMethod]
    public void Decode_TwoDigitModifierCutShort_WaitsThenDropsTheFragment()
    {
        InputDecoding decoding = new();
        decoding.Decoder.Decode(Bytes("\e[1;1"));
        decoding.Clock.Advance(LongPause);
        decoding.Decoder.DecodeExpired();

        IReadOnlyList<FzfTerminalEvent> events = decoding.Decoder.Decode(Bytes("\r"));

        CollectionAssert.AreEqual(new FzfTerminalEvent[] { Character("\e[", '[', Alt), Character("1", '1'), Character(";", ';'), Character("1", '1'), Key("\r", FzfKey.Enter) }, events.ToList());
    }

    [TestMethod]
    public void Decode_TwoDigitModifierCutShortAfterItsDigits_WaitsThenDropsTheFragment()
    {
        InputDecoding decoding = new();
        decoding.Decoder.Decode(Bytes("\e[1;12"));
        decoding.Clock.Advance(LongPause);
        decoding.Decoder.DecodeExpired();

        IReadOnlyList<FzfTerminalEvent> events = decoding.Decoder.Decode(Bytes("\r"));

        Assert.AreEqual(Character("\e[", '[', Alt), events[0]);
        Assert.AreEqual(Key("\r", FzfKey.Enter), events[^1]);
    }

    [TestMethod]
    public void Decode_DroppedSequenceLongerThanItsFrame_KeepsTheByteAfterTheFrame()
    {
        AssertDecodes("\e[3;1u~", Character("~", '~'));
    }
}
