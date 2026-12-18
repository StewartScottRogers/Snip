using System.Text;
using Snip.Fzf.Terminal.Model;
using static Snip.Fzf.Terminal.UnitTests.Input.InputDecoding;

namespace Snip.Fzf.Terminal.UnitTests.Input;

/// <summary>Bracketed paste, <c>ESC[200~</c> ... <c>ESC[201~</c>, delivered whole.</summary>
[TestClass]
public sealed class PasteInputTests
{
    [TestMethod]
    public void Decode_BracketedPaste_IsOnePasteEventThenTheNextKey()
    {
        // Measured: \033[200~ab\033[201~c types abc.
        AssertDecodes("\e[200~ab\e[201~c", new FzfPasteEvent("ab"), Character("c", 'c'));
    }

    [TestMethod]
    public void Decode_PasteWithControlCharacters_KeepsThemInTheText()
    {
        // fzf reads a pasted newline as ctrl-j (measured); the finder replays the text through a decoder for that.
        AssertDecodes("\e[200~a\nb\e[201~", new FzfPasteEvent("a\nb"));
    }

    [TestMethod]
    public void Decode_PasteOfUtf8_IsDecodedText()
    {
        InputDecoding decoding = new();
        byte[] input = [.. Bytes("\e[200~"), .. Encoding.UTF8.GetBytes("é😀"), .. Bytes("\e[201~")];

        IReadOnlyList<FzfTerminalEvent> events = decoding.Decoder.Decode(input);

        CollectionAssert.AreEqual(new FzfTerminalEvent[] { new FzfPasteEvent("é😀") }, events.ToList());
    }

    [TestMethod]
    public void Decode_PasteSplitAcrossReads_IsOneEventOnceItEnds()
    {
        InputDecoding decoding = new();

        IReadOnlyList<FzfTerminalEvent> first = decoding.Decoder.Decode(Bytes("\e[200~hel"));
        decoding.Clock.Advance(LongPause);
        IReadOnlyList<FzfTerminalEvent> waiting = decoding.Decoder.DecodeExpired();
        TimeSpan? untilExpiry = decoding.Decoder.TimeUntilExpiry;
        IReadOnlyList<FzfTerminalEvent> second = decoding.Decoder.Decode(Bytes("lo\e[20"));
        IReadOnlyList<FzfTerminalEvent> third = decoding.Decoder.Decode(Bytes("1~"));

        Assert.IsEmpty(first);
        Assert.IsEmpty(waiting);
        Assert.IsNull(untilExpiry);
        Assert.IsEmpty(second);
        CollectionAssert.AreEqual(new FzfTerminalEvent[] { new FzfPasteEvent("hello") }, third.ToList());
    }

    [TestMethod]
    public void Decode_EmptyPaste_IsEmptyText()
    {
        AssertDecodes("\e[200~\e[201~", new FzfPasteEvent(string.Empty));
    }

    [TestMethod]
    public void Decode_PasteEndWithoutBegin_IsDropped()
    {
        AssertDecodes("\e[201~x", Character("x", 'x'));
    }

    [TestMethod]
    public void Decode_LongPasteStillArriving_WaitsWithoutLimit()
    {
        InputDecoding decoding = new();

        IReadOnlyList<FzfTerminalEvent> events = decoding.Decoder.Decode(Bytes("\e[200~" + new string('x', 300)));

        Assert.IsEmpty(events);
        Assert.IsNull(decoding.Decoder.TimeUntilExpiry);
    }
}
