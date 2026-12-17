using Snip.Eza.Render.Colours.Theme;

namespace Snip.Eza.Render.UnitTests.Colours.Theme;

[TestClass]
public sealed class AnsiStyleTests
{
    private const string Escape = "\u001b";

    [TestMethod]
    public void Prefix_AllAttributesBackgroundAndForeground_WritesAttributesThenBackgroundThenForeground()
    {
        AnsiStyle style = AnsiStyle.FromCodes("33;43;4;1;3;2;5;7;8;9");

        string prefix = style.Prefix;

        Assert.AreEqual($"{Escape}[1;2;3;4;5;7;8;9;43;33m", prefix);
    }

    [TestMethod]
    public void Prefix_Plain_IsEmpty()
    {
        string prefix = AnsiStyle.Plain.Prefix;

        Assert.AreEqual(string.Empty, prefix);
        Assert.IsTrue(AnsiStyle.Plain.IsPlain);
    }

    [TestMethod]
    [DataRow("1", false)]
    [DataRow("33", false)]
    [DataRow("43", false)]
    [DataRow("", true)]
    public void IsPlain_Codes_IsTrueOnlyWithoutAttributesOrColours(string codes, bool expected)
    {
        bool plain = AnsiStyle.FromCodes(codes).IsPlain;

        Assert.AreEqual(expected, plain);
    }

    [TestMethod]
    public void Paint_Style_WrapsTextInPrefixAndReset()
    {
        string painted = AnsiStyle.FromCodes("1;34").Paint("dir");

        Assert.AreEqual($"{Escape}[1;34mdir{Escape}[0m", painted);
    }

    [TestMethod]
    public void Paint_Plain_WritesBareText()
    {
        string painted = AnsiStyle.Plain.Paint("a.txt");

        Assert.AreEqual("a.txt", painted);
    }

    [TestMethod]
    [DataRow("1;33", "1;31", "[31m")]
    [DataRow("33", "1;33", "[1m")]
    [DataRow("1;31", "1;4;32", "[4;32m")]
    [DataRow("1;32", "1;90", "[90m")]
    [DataRow("1;90", "33", "[0m\u001b[33m")]
    [DataRow("1;31", "35", "[0m\u001b[35m")]
    [DataRow("43;31", "31", "[0m\u001b[31m")]
    [DataRow("33", "43;33", "[43m")]
    [DataRow("", "1;33", "[1;33m")]
    [DataRow("32", "", "[0m")]
    public void Infix_AdjacentStyles_WritesWhatEzaWrites(string from, string to, string expected)
    {
        string infix = AnsiStyle.Infix(AnsiStyle.FromCodes(from), AnsiStyle.FromCodes(to));

        Assert.AreEqual(Escape + expected, infix);
    }

    [TestMethod]
    [DataRow("", "")]
    [DataRow("1;33", "1;33")]
    public void Infix_NothingChanges_IsEmpty(string from, string to)
    {
        string infix = AnsiStyle.Infix(AnsiStyle.FromCodes(from), AnsiStyle.FromCodes(to));

        Assert.AreEqual(string.Empty, infix);
    }

    [TestMethod]
    public void Infix_ForegroundSwitchedOff_ResetsAndWritesTheWholePrefix()
    {
        string infix = AnsiStyle.Infix(AnsiStyle.FromCodes("1;33"), AnsiStyle.FromCodes("1"));

        Assert.AreEqual($"{Escape}[0m{Escape}[1m", infix);
    }

    [TestMethod]
    public void Infix_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => AnsiStyle.Infix(null!, AnsiStyle.Plain));
        Assert.ThrowsExactly<ArgumentNullException>(() => AnsiStyle.Infix(AnsiStyle.Plain, null!));
    }

    [TestMethod]
    [DataRow("97", "97", null)]
    [DataRow("107", null, "107")]
    [DataRow("40", null, "40")]
    [DataRow("30", "30", null)]
    public void FromCodes_ColourCode_SetsForegroundOrBackground(string codes, string? foreground, string? background)
    {
        AnsiStyle style = AnsiStyle.FromCodes(codes);

        Assert.AreEqual(foreground, style.Foreground);
        Assert.AreEqual(background, style.Background);
    }

    [TestMethod]
    [DataRow("6")]
    [DataRow("0")]
    [DataRow("38")]
    [DataRow("48")]
    [DataRow("98")]
    [DataRow("108")]
    [DataRow("x")]
    public void FromCodes_UnknownCode_ThrowsFormatException(string codes)
    {
        Assert.ThrowsExactly<FormatException>(() => AnsiStyle.FromCodes(codes));
    }
}
