using System.Text;
using Snip.Fzf.Terminal.Input;
using Snip.Fzf.Terminal.Model;
using static Snip.Fzf.Terminal.UnitTests.Input.InputDecoding;

namespace Snip.Fzf.Terminal.UnitTests.Input;

/// <summary>Escape alone against Alt and a key, decided by the escape delay on the injected clock (measured on fzf 0.76.0).</summary>
[TestClass]
public sealed class EscapeAndAltInputTests
{
    [TestMethod]
    public void Decode_EscapeAlone_WaitsForTheEscapeDelay()
    {
        InputDecoding decoding = new();

        IReadOnlyList<FzfTerminalEvent> events = decoding.Decoder.Decode(Bytes("\e"));
        decoding.Clock.Advance(TimeSpan.FromMilliseconds(40));

        Assert.IsEmpty(events);
        Assert.AreEqual(TimeSpan.FromMilliseconds(60), decoding.Decoder.TimeUntilExpiry);
        Assert.IsEmpty(decoding.Decoder.DecodeExpired());
    }

    [TestMethod]
    public void DecodeExpired_EscapeAloneAfterTheDelay_IsEscape()
    {
        InputDecoding decoding = new();
        decoding.Decoder.Decode(Bytes("\e"));
        decoding.Clock.Advance(FzfInputDecoder.DefaultEscapeDelay);

        IReadOnlyList<FzfTerminalEvent> events = decoding.Decoder.DecodeExpired();

        CollectionAssert.AreEqual(new FzfTerminalEvent[] { Escape }, events.ToList());
        Assert.IsNull(decoding.Decoder.TimeUntilExpiry);
    }

    [TestMethod]
    public void TimeUntilExpiry_PastTheDelay_IsZero()
    {
        InputDecoding decoding = new();
        decoding.Decoder.Decode(Bytes("\e"));

        decoding.Clock.Advance(TimeSpan.FromSeconds(5));

        Assert.AreEqual(TimeSpan.Zero, decoding.Decoder.TimeUntilExpiry);
    }

    [TestMethod]
    public void Decode_KeyWithinTheDelayAfterEscape_IsAltAndTheKey()
    {
        // Measured: \033, 30 ms, a logs alt-a.
        InputDecoding decoding = new();
        decoding.Decoder.Decode(Bytes("\e"));
        decoding.Clock.Advance(TimeSpan.FromMilliseconds(30));

        IReadOnlyList<FzfTerminalEvent> events = decoding.Decoder.Decode(Bytes("a"));

        CollectionAssert.AreEqual(new FzfTerminalEvent[] { Character("\ea", 'a', FzfKeyModifiers.Alt) }, events.ToList());
    }

    [TestMethod]
    public void Decode_KeyAfterTheDelayAfterEscape_IsEscapeThenTheKey()
    {
        // Measured: \033, 400 ms, a logs esc and types a.
        InputDecoding decoding = new();
        decoding.Decoder.Decode(Bytes("\e"));
        decoding.Clock.Advance(TimeSpan.FromMilliseconds(400));

        IReadOnlyList<FzfTerminalEvent> events = decoding.Decoder.Decode(Bytes("a"));

        CollectionAssert.AreEqual(new FzfTerminalEvent[] { Escape, Character("a", 'a') }, events.ToList());
    }

    [TestMethod]
    public void Decode_ZeroEscapeDelay_EscapeIsReadAtOnce()
    {
        InputDecoding decoding = new(TimeSpan.Zero);

        IReadOnlyList<FzfTerminalEvent> events = decoding.Decoder.Decode(Bytes("\e"));

        CollectionAssert.AreEqual(new FzfTerminalEvent[] { Escape }, events.ToList());
    }

    [TestMethod]
    [DataRow("\ea", 'a')]
    [DataRow("\eA", 'A')]
    [DataRow("\e1", '1')]
    [DataRow("\e_", '_')]
    [DataRow("\e]", ']')]
    [DataRow("\eP", 'P')]
    public void Decode_EscapeAndCharacterInOneRead_IsAltAndTheCharacter(string input, char character)
    {
        AssertDecodes(input, Character(input, character, FzfKeyModifiers.Alt));
    }

    [TestMethod]
    public void Decode_EscapeAndSpace_IsAltSpace()
    {
        AssertDecodes("\e ", Key("\e ", FzfKey.Space, FzfKeyModifiers.Alt));
    }

    [TestMethod]
    public void Decode_EscapeAndDelete127_IsAltBackspace()
    {
        AssertDecodes("\e\u007f", Key("\e\u007f", FzfKey.Backspace, FzfKeyModifiers.Alt));
    }

    [TestMethod]
    public void Decode_EscapeAndCtrlH_IsCtrlAltBackspace()
    {
        AssertDecodes("\e\b", Key("\e\b", FzfKey.Backspace, FzfKeyModifiers.Ctrl | FzfKeyModifiers.Alt));
    }

    [TestMethod]
    [DataRow("\e\r", 'm')]
    [DataRow("\e\t", 'i')]
    [DataRow("\e\u0001", 'a')]
    [DataRow("\e\u001a", 'z')]
    public void Decode_EscapeAndControlLetter_IsCtrlAltAndTheLetter(string input, char letter)
    {
        // Measured: \033\r logs ctrl-alt-m, which is how fzf names alt-enter.
        AssertDecodes(input, Character(input, letter, FzfKeyModifiers.Ctrl | FzfKeyModifiers.Alt));
    }

    [TestMethod]
    public void Decode_TwoEscapes_IsOneEscapeAtOnce()
    {
        // Measured: \033\033 logs one esc.
        InputDecoding decoding = new();

        IReadOnlyList<FzfTerminalEvent> events = decoding.Decoder.Decode(Bytes("\e\e"));

        CollectionAssert.AreEqual(new FzfTerminalEvent[] { Key("\e\e", FzfKey.Escape) }, events.ToList());
    }

    [TestMethod]
    public void Decode_ThreeEscapes_IsOneEscape()
    {
        AssertDecodes("\e\e\e", Key("\e\e\e", FzfKey.Escape));
    }

    [TestMethod]
    [DataRow("\e\e[A", FzfKey.Up)]
    [DataRow("\e\e[B", FzfKey.Down)]
    [DataRow("\e\e[C", FzfKey.Right)]
    [DataRow("\e\e[D", FzfKey.Left)]
    [DataRow("\e\eOA", FzfKey.Up)]
    public void Decode_EscapeBeforeAnArrow_IsAltArrow(string input, FzfKey key)
    {
        // Measured: \033\033[A logs alt-up, \033\033[B alt-down.
        AssertDecodes(input, Key(input, key, FzfKeyModifiers.Alt));
    }

    [TestMethod]
    public void Decode_EscapeBeforeHome_IsHomeWithoutAlt()
    {
        // Measured: \033\033[H logs home.
        AssertDecodes("\e\e[H", Key("\e\e[H", FzfKey.Home));
    }

    [TestMethod]
    public void Decode_EscapeBeforeAltKey_IsTheAltKey()
    {
        // Measured: \033\033a logs alt-a.
        AssertDecodes("\e\ea", Character("\e\ea", 'a', FzfKeyModifiers.Alt));
    }

    [TestMethod]
    public void Decode_EscapeBeforeEscapeAndControlLetter_IsCtrlAltLetter()
    {
        AssertDecodes("\e\e\u0001", Character("\e\e\u0001", 'a', FzfKeyModifiers.Ctrl | FzfKeyModifiers.Alt));
    }

    [TestMethod]
    public void Decode_EscapeAndTwoByteCharacter_IsAltAndTheCharacter()
    {
        InputDecoding decoding = new();
        decoding.Decoder.Decode([0x1b, 0xc3]);
        decoding.Clock.Advance(TimeSpan.FromMilliseconds(20));

        IReadOnlyList<FzfTerminalEvent> events = decoding.Decoder.Decode([0xa9]);

        CollectionAssert.AreEqual(new FzfTerminalEvent[] { new FzfKeyEvent(FzfKey.Character, FzfKeyModifiers.Alt, new Rune('é'), [0x1b, 0xc3, 0xa9]) }, events.ToList());
    }

    [TestMethod]
    public void Decode_EscapeAndInvalidByte_IsAltReplacementCharacter()
    {
        InputDecoding decoding = new();

        IReadOnlyList<FzfTerminalEvent> events = decoding.Decoder.Decode([0x1b, 0xff, (byte)'q']);

        CollectionAssert.AreEqual(new FzfTerminalEvent[] { new FzfKeyEvent(FzfKey.Character, FzfKeyModifiers.Alt, Rune.ReplacementChar, [0x1b, 0xff]), Character("q", 'q') }, events.ToList());
    }

    [TestMethod]
    [DataRow("\e[")]
    [DataRow("\eO")]
    public void Decode_LoneIntroducer_WaitsForTheNextKeyWithoutLimit(string input)
    {
        InputDecoding decoding = new();

        decoding.Decoder.Decode(Bytes(input));
        decoding.Clock.Advance(InputDecoding.LongPause);

        Assert.IsEmpty(decoding.Decoder.DecodeExpired());
        Assert.IsNull(decoding.Decoder.TimeUntilExpiry);
    }

    [TestMethod]
    [DataRow("\e[", '[')]
    [DataRow("\eO", 'O')]
    public void Decode_LoneIntroducerThenKeyLater_IsAltIntroducerThenTheKey(string input, char introducer)
    {
        // Measured: \033[, 400 ms, q logs alt-[ and types q; \033O likewise logs alt-O.
        AssertDecodes([input, "q"], Character(input, introducer, FzfKeyModifiers.Alt), Character("q", 'q'));
    }

    [TestMethod]
    public void Decode_UnfinishedSequenceThenOneDigit_DropsOnlyTheWaitingBytes()
    {
        InputDecoding decoding = new();
        decoding.Decoder.Decode(Bytes("\e["));
        decoding.Clock.Advance(InputDecoding.LongPause);
        decoding.Decoder.DecodeExpired();

        decoding.Decoder.Decode(Bytes("1"));
        decoding.Clock.Advance(InputDecoding.LongPause);
        IReadOnlyList<FzfTerminalEvent> events = decoding.Decoder.DecodeExpired();

        CollectionAssert.AreEqual(new FzfTerminalEvent[] { Character("1", '1') }, events.ToList());
    }

    [TestMethod]
    public void Constructor_NullClock_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfInputDecoder(null!));
    }

    [TestMethod]
    public void Constructor_NegativeDelay_IsZero()
    {
        FzfInputDecoder decoder = new(new ManualClock(), TimeSpan.FromMilliseconds(-5));

        Assert.AreEqual(TimeSpan.Zero, decoder.EscapeDelay);
    }

    [TestMethod]
    [DataRow(null, 100)]
    [DataRow("", 100)]
    [DataRow("abc", 100)]
    [DataRow("25", 25)]
    [DataRow("+40", 40)]
    [DataRow("-5", 0)]
    [DataRow("0", 0)]
    public void EscapeDelayFrom_EscDelayVariable_IsItsMillisecondsOrTheDefault(string? value, int milliseconds)
    {
        Assert.AreEqual(TimeSpan.FromMilliseconds(milliseconds), FzfInputDecoder.EscapeDelayFrom(value));
    }

    [TestMethod]
    public void Decode_LongerEscapeDelay_WaitsThatLongForAnUnfinishedSequence()
    {
        InputDecoding decoding = new(TimeSpan.FromMilliseconds(300));

        decoding.Decoder.Decode(Bytes("\e[1"));

        Assert.AreEqual(TimeSpan.FromMilliseconds(300), decoding.Decoder.TimeUntilExpiry);
    }

    [TestMethod]
    public void Decode_ShorterEscapeDelay_StillWaitsTheDefaultForAnUnfinishedSequence()
    {
        InputDecoding decoding = new(TimeSpan.FromMilliseconds(10));

        decoding.Decoder.Decode(Bytes("\e[1"));

        Assert.AreEqual(FzfInputDecoder.DefaultEscapeDelay, decoding.Decoder.TimeUntilExpiry);
    }

    [TestMethod]
    public void TimeUntilExpiry_NothingRead_IsNull()
    {
        Assert.IsNull(new InputDecoding().Decoder.TimeUntilExpiry);
    }

    [TestMethod]
    public void Decode_EscapeAndContinuationBytes_IsAltReplacementThenEscapes()
    {
        InputDecoding decoding = new();

        IReadOnlyList<FzfTerminalEvent> events = decoding.Decoder.Decode([0x1b, 0x80, 0x80, 0x80]);

        CollectionAssert.AreEqual(
            new FzfTerminalEvent[]
            {
                new FzfKeyEvent(FzfKey.Character, FzfKeyModifiers.Alt, Rune.ReplacementChar, [0x1b, 0x80]),
                new FzfKeyEvent(FzfKey.Escape, FzfKeyModifiers.None, null, [0x80]),
                new FzfKeyEvent(FzfKey.Escape, FzfKeyModifiers.None, null, [0x80]),
            },
            events.ToList());
    }

    [TestMethod]
    public void Decode_UnfinishedSequenceStillDroppedAfterTheNextRead_DropsOnlyItsOwnBytes()
    {
        InputDecoding decoding = new();
        decoding.Decoder.Decode(Bytes("\e[2;"));
        decoding.Clock.Advance(LongPause);
        decoding.Decoder.DecodeExpired();

        decoding.Decoder.Decode(Bytes("5"));
        decoding.Clock.Advance(LongPause);
        IReadOnlyList<FzfTerminalEvent> events = decoding.Decoder.DecodeExpired();

        CollectionAssert.AreEqual(new FzfTerminalEvent[] { Character("5", '5') }, events.ToList());
    }

    [TestMethod]
    public void Decode_UnfinishedSequenceThenPaste_IsThePaste()
    {
        InputDecoding decoding = new();
        decoding.Decoder.Decode(Bytes("\e["));
        decoding.Clock.Advance(LongPause);
        decoding.Decoder.DecodeExpired();

        IReadOnlyList<FzfTerminalEvent> events = decoding.Decoder.Decode(Bytes("200~hi\e[201~"));

        CollectionAssert.AreEqual(new FzfTerminalEvent[] { new FzfPasteEvent("hi") }, events.ToList());
    }
}
