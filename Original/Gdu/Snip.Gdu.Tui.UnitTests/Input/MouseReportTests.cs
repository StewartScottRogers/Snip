using System.Text;

namespace Snip.Gdu.Tui.Input;

/// <summary>The mouse reports <see cref="KeyDecoder"/> reads, and what it does with bytes no terminal should send.</summary>
[TestClass]
public sealed class MouseReportTests
{
    private readonly KeyDecoder decoder = new();

    [TestMethod]
    public void Decode_PressAndRelease_AreReportsWithCellsFromZero()
    {
        IReadOnlyList<KeyPress> keys = Decode("\e[<0;5;3M\e[<2;1;1m\e[<65;200;100M");

        CollectionAssert.AreEqual(
            new[] { Report(0, false, 4, 2), Report(2, true, 0, 0), Report(65, false, 199, 99) },
            keys.ToArray());
    }

    [TestMethod]
    public void Decode_AReportSplitAcrossReads_IsJoined()
    {
        Assert.IsEmpty(Decode("\e[<0;5"));

        CollectionAssert.AreEqual(new[] { Report(0, false, 4, 2) }, Decode(";3M").ToArray());
    }

    [TestMethod]
    [DataRow("\e[<M")]
    [DataRow("\e[<0;5M")]
    [DataRow("\e[<0;;3m")]
    [DataRow("\e[<;;M")]
    [DataRow("\e[<0;99999999999;3M")]
    [DataRow("\e[<0;5;3A")]
    [DataRow("\e[<0;5;3~")]
    [DataRow("\e[0;5;3m")]
    public void Decode_AMalformedReport_IsIgnored_AndTheNextKeyRead(string report) =>
        CollectionAssert.AreEqual(new[] { KeyPress.Typed('x') }, Decode(report + "x").ToArray());

    // Its bytes could else be taken for keys: column 68 is 'd', which deletes.
    [TestMethod]
    public void Decode_TheOlderReport_TakesItsThreeBytesWithIt()
    {
        Assert.IsEmpty(Decode("\e[M d"));

        CollectionAssert.AreEqual(new[] { KeyPress.Typed('x') }, Decode("yx").ToArray());
    }

    [TestMethod]
    public void Decode_ASequenceBrokenOff_LeavesTheNextOne() =>
        CollectionAssert.AreEqual(new[] { new KeyPress(KeyKind.Up), KeyPress.Typed('x') }, Decode("\e[<0;1\e[A\e[<0\u0007x").ToArray());

    [TestMethod]
    public void Decode_AHugeSequence_IsSkippedToItsEnd()
    {
        string huge = new('9', 100_000);

        Assert.IsEmpty(Decode("\e[<" + huge));
        Assert.IsEmpty(Decode(huge));
        CollectionAssert.AreEqual(new[] { KeyPress.Typed('x') }, Decode(";3;4Mx").ToArray());
    }

    [TestMethod]
    public void Decode_AnEscapeAfterAHugeSequence_StartsAnew()
    {
        Decode("\e[" + new string('1', 100));

        CollectionAssert.AreEqual(new[] { new KeyPress(KeyKind.Down) }, Decode("11\e[B").ToArray());
    }

    [TestMethod]
    public void Expire_AfterAHugeSequence_ReadsKeysAgain()
    {
        Decode("\e[" + new string('1', 100));

        Assert.IsEmpty(decoder.Expire());

        CollectionAssert.AreEqual(new[] { KeyPress.Typed('1') }, Decode("1").ToArray());
    }

    private static KeyPress Report(int code, bool isRelease, int column, int row) =>
        new(KeyKind.Mouse, Mouse: new MouseReport(code, isRelease, column, row));

    private IReadOnlyList<KeyPress> Decode(string bytes) => decoder.Decode(Encoding.Latin1.GetBytes(bytes));
}
