using System.Text;
using Snip.Fzf.Terminal.Input;
using Snip.Fzf.Terminal.Model;
using static Snip.Fzf.Terminal.UnitTests.Input.InputDecoding;

namespace Snip.Fzf.Terminal.UnitTests.Input;

/// <summary>Printable characters and UTF-8, including characters split across reads.</summary>
[TestClass]
public sealed class CharacterInputTests
{
    [TestMethod]
    [DataRow("a", 'a')]
    [DataRow("Z", 'Z')]
    [DataRow("~", '~')]
    [DataRow("[", '[')]
    public void Decode_AsciiCharacter_IsCharacterKey(string input, char character)
    {
        AssertDecodes(input, Character(input, character));
    }

    [TestMethod]
    public void Decode_Space_IsSpaceKey()
    {
        AssertDecodes(" ", Key(" ", FzfKey.Space));
    }

    [TestMethod]
    public void Decode_SeveralCharactersInOneRead_IsOneKeyEach()
    {
        AssertDecodes("ab", Character("a", 'a'), Character("b", 'b'));
    }

    [TestMethod]
    public void Decode_TwoByteCharacter_IsThatCharacter()
    {
        InputDecoding decoding = new();

        IReadOnlyList<FzfTerminalEvent> events = decoding.Decoder.Decode([0xc3, 0xa9]);

        CollectionAssert.AreEqual(new FzfTerminalEvent[] { new FzfKeyEvent(FzfKey.Character, FzfKeyModifiers.None, new Rune('é'), [0xc3, 0xa9]) }, events.ToList());
    }

    [TestMethod]
    public void Decode_FourByteCharacterSplitAcrossThreeReads_IsOneKeyOnceComplete()
    {
        InputDecoding decoding = new();
        byte[] smile = Encoding.UTF8.GetBytes("😀");

        IReadOnlyList<FzfTerminalEvent> first = decoding.Decoder.Decode(smile.AsSpan(0, 1));
        IReadOnlyList<FzfTerminalEvent> second = decoding.Decoder.Decode(smile.AsSpan(1, 2));
        decoding.Clock.Advance(TimeSpan.FromMilliseconds(50));
        IReadOnlyList<FzfTerminalEvent> third = decoding.Decoder.Decode(smile.AsSpan(3));

        Assert.IsEmpty(first);
        Assert.IsEmpty(second);
        CollectionAssert.AreEqual(new FzfTerminalEvent[] { new FzfKeyEvent(FzfKey.Character, FzfKeyModifiers.None, Rune.GetRuneAt("😀", 0), smile) }, third.ToList());
    }

    [TestMethod]
    public void Decode_CharacterSplitAcrossTwoReads_WaitsForTheEscapeDelay()
    {
        InputDecoding decoding = new();

        decoding.Decoder.Decode([0xc3]);

        Assert.AreEqual(FzfInputDecoder.DefaultEscapeDelay, decoding.Decoder.TimeUntilExpiry);
    }

    [TestMethod]
    public void DecodeExpired_PartialCharacterAfterTheDelay_IsEscapeAsFzfReadsInvalidUtf8()
    {
        // Measured on fzf 0.76.0: \303, then \251q after the wait, logs esc esc and types q.
        InputDecoding decoding = new();
        decoding.Decoder.Decode([0xc3]);
        decoding.Clock.Advance(FzfInputDecoder.DefaultEscapeDelay);

        IReadOnlyList<FzfTerminalEvent> expired = decoding.Decoder.DecodeExpired();
        IReadOnlyList<FzfTerminalEvent> rest = decoding.Decoder.Decode([0xa9, (byte)'q']);

        CollectionAssert.AreEqual(new FzfTerminalEvent[] { new FzfKeyEvent(FzfKey.Escape, FzfKeyModifiers.None, null, [0xc3]) }, expired.ToList());
        CollectionAssert.AreEqual(new FzfTerminalEvent[] { new FzfKeyEvent(FzfKey.Escape, FzfKeyModifiers.None, null, [0xa9]), Character("q", 'q') }, rest.ToList());
    }

    [TestMethod]
    public void Decode_InvalidByte_IsEscapeAndKeepsTheNextKey()
    {
        // Measured on fzf 0.76.0: \377 then q logs esc and types q.
        AssertDecodes("\u00ffq", Key("\u00ff", FzfKey.Escape), Character("q", 'q'));
    }

    [TestMethod]
    public void Decode_LeadByteBeforeAnAsciiByte_IsEscapeThenTheCharacter()
    {
        AssertDecodes("\u00c3a", Key("\u00c3", FzfKey.Escape), Character("a", 'a'));
    }

    [TestMethod]
    public void Decode_ReplacementCharacter_IsEscapePerByteAsGoCannotTellItFromInvalid()
    {
        InputDecoding decoding = new();

        IReadOnlyList<FzfTerminalEvent> events = decoding.Decoder.Decode([0xef, 0xbf, 0xbd]);

        Assert.HasCount(3, events);
        Assert.IsTrue(events.All(e => e is FzfKeyEvent { Key: FzfKey.Escape, Bytes.Count: 1 }));
    }
}
