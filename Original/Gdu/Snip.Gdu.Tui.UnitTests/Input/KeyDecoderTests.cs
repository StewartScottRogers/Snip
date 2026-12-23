using System.Text;

namespace Snip.Gdu.Tui.Input;

[TestClass]
public sealed class KeyDecoderTests
{
    private readonly KeyDecoder decoder = new();

    [TestMethod]
    [DataRow("\e[A", nameof(KeyKind.Up))]
    [DataRow("\eOB", nameof(KeyKind.Down))]
    [DataRow("\e[1;5C", nameof(KeyKind.Right))]
    [DataRow("\e[D", nameof(KeyKind.Left))]
    [DataRow("\e[H", nameof(KeyKind.Home))]
    [DataRow("\e[1~", nameof(KeyKind.Home))]
    [DataRow("\e[7~", nameof(KeyKind.Home))]
    [DataRow("\e[F", nameof(KeyKind.End))]
    [DataRow("\e[4~", nameof(KeyKind.End))]
    [DataRow("\e[8~", nameof(KeyKind.End))]
    [DataRow("\e[5~", nameof(KeyKind.PageUp))]
    [DataRow("\e[6;5~", nameof(KeyKind.PageDown))]
    [DataRow("\u0002", nameof(KeyKind.PageUp))]
    [DataRow("\u0006", nameof(KeyKind.PageDown))]
    [DataRow("\u0003", nameof(KeyKind.Interrupt))]
    [DataRow("\t", nameof(KeyKind.Tab))]
    [DataRow("\e[Z", nameof(KeyKind.BackTab))]
    [DataRow("\r", nameof(KeyKind.Enter))]
    [DataRow("\u001a", nameof(KeyKind.Suspend))]
    [DataRow("\u007f", nameof(KeyKind.Backspace))]
    [DataRow("\b", nameof(KeyKind.Backspace))]
    [DataRow("\e[3~", nameof(KeyKind.Delete))]
    [DataRow("\u0004", nameof(KeyKind.Delete))]
    [DataRow("\u0001", nameof(KeyKind.LineStart))]
    [DataRow("\u0005", nameof(KeyKind.LineEnd))]
    [DataRow("\v", nameof(KeyKind.DeleteToLineEnd))]
    [DataRow("\u0015", nameof(KeyKind.DeleteLine))]
    [DataRow("\u0017", nameof(KeyKind.DeleteWordBefore))]
    public void Decode_AKey_IsItsKind(string sent, string expected) =>
        Assert.AreSequenceEqual([new KeyPress(Enum.Parse<KeyKind>(expected))], Decode(sent));

    [TestMethod]
    [DataRow("\e[I")]
    [DataRow("\ed")]
    [DataRow("\u0010")]
    [DataRow("😀")]
    public void Decode_AKeyTheUiDoesNotKnow_IsDroppedWhole(string sent) =>
        Assert.AreSequenceEqual([KeyPress.Typed('q')], Decode(sent + "q"));

    [TestMethod]
    public void Decode_InvalidByte_IsDropped() =>
        Assert.AreSequenceEqual([KeyPress.Typed('q')], decoder.Decode([0xFF, (byte)'q']));

    [TestMethod]
    [DataRow(new byte[] { 0xC3 }, new byte[] { 0xA9 })]
    [DataRow(new byte[] { 0x1B, 0xC3 }, new byte[] { 0xA9, 0xC3, 0xA9 })]
    public void Decode_ACharacterSplitAcrossReads_IsJoined(byte[] first, byte[] second)
    {
        Assert.IsEmpty(decoder.Decode(first));
        Assert.AreSequenceEqual([KeyPress.Typed('é')], decoder.Decode(second));
    }

    [TestMethod]
    [DataRow("\e", "[A")]
    [DataRow("\e[", "A")]
    [DataRow("\eO", "A")]
    public void Decode_ASequenceSplitAcrossReads_IsJoined(string first, string second)
    {
        Assert.IsEmpty(Decode(first));
        Assert.AreSequenceEqual([new KeyPress(KeyKind.Up)], Decode(second));
    }

    [TestMethod]
    public void Decode_TwoEscapes_AreOneKeyUntilMoreIsKnown()
    {
        Assert.AreSequenceEqual([new KeyPress(KeyKind.Escape)], Decode("\e\e"));
        Assert.AreSequenceEqual([new KeyPress(KeyKind.Escape)], decoder.Expire());
    }

    [TestMethod]
    public void Expire_AnUnfinishedSequence_IsDropped()
    {
        Decode("\e[1");

        Assert.IsEmpty(decoder.Expire());
        Assert.AreSequenceEqual([KeyPress.Typed('q')], Decode("q"));
    }

    private IReadOnlyList<KeyPress> Decode(string sent) => decoder.Decode(Encoding.UTF8.GetBytes(sent));
}
