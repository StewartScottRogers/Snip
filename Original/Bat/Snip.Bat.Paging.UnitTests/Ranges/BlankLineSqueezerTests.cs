using System.Text;
using Snip.Bat.Paging.Ranges;

namespace Snip.Bat.Paging.Tests.Ranges;

/// <summary>Pins BlankLineSqueezer to what bat 0.27.0 printed with -s and --squeeze-limit, measured with the pinned binary.</summary>
[TestClass]
public sealed class BlankLineSqueezerTests
{
    private const string SqueezeFixture = "a\n\n\n\nb\tc\n";

    [TestMethod]
    public void ForOptions_SqueezeBlank_KeepsOneBlankLine()
    {
        string printed = PlainPrinting.Print(SqueezeFixture, [], BlankLineSqueezer.ForOptions(true, null));

        Assert.AreEqual("a\n\nb\tc\n", printed);
    }

    [TestMethod]
    [DataRow(0UL, "a\nb\tc\n")]
    [DataRow(1UL, "a\n\nb\tc\n")]
    [DataRow(2UL, "a\n\n\nb\tc\n")]
    [DataRow(5UL, "a\n\n\n\nb\tc\n")]
    public void ForOptions_SqueezeLimit_KeepsThatManyBlankLines(ulong limit, string expected)
    {
        BlankLineSqueezer? squeezer = BlankLineSqueezer.ForOptions(true, limit);

        string printed = PlainPrinting.Print(SqueezeFixture, [], squeezer);

        Assert.IsNotNull(squeezer);
        Assert.AreEqual(limit, squeezer.Limit);
        Assert.AreEqual(expected, printed);
    }

    [TestMethod]
    public void ForOptions_SqueezeLimitWithoutSqueezeBlank_SqueezesNothing()
    {
        Assert.IsNull(BlankLineSqueezer.ForOptions(false, 0));
    }

    [TestMethod]
    public void Admit_CarriageReturnLines_CountAsBlankButSpacesDoNot()
    {
        string printed = PlainPrinting.Print("a\r\n\r\n \n\n\nb", [], new BlankLineSqueezer(1));

        Assert.AreEqual("a\r\n\r\n \n\nb", printed);
    }

    [TestMethod]
    public void Admit_LimitZero_DropsCrlfBlanksToo()
    {
        string printed = PlainPrinting.Print("a\r\n\r\n \n\n\nb", [], new BlankLineSqueezer(0));

        Assert.AreEqual("a\r\n \nb", printed);
    }

    [TestMethod]
    public void Admit_PlainPrinterCountsOutOfRangeBlanks_DropsTheFirstInRangeBlank()
    {
        string printed = PlainPrinting.Print("a\n\n\nb\n", ["3:"], new BlankLineSqueezer(1));

        Assert.AreEqual("b\n", printed);
    }

    [TestMethod]
    public void Admit_InvalidUtf8_IsNotBlank()
    {
        BlankLineSqueezer squeezer = new(0);

        bool admitted = squeezer.Admit([0xFF, (byte)'\n']);

        Assert.IsTrue(admitted);
        Assert.IsFalse(squeezer.Admit(Encoding.ASCII.GetBytes("\n")));
    }
}
