using Snip.Eza.Render.Colours.Environment;
using Snip.Eza.Render.Colours.Theme;

namespace Snip.Eza.Render.UnitTests.Colours.Environment;

[TestClass]
public sealed class SgrValueParserTests
{
    private const string Escape = "\u001b";

    // Each prefix was measured from eza 0.23.5 on Windows: EZA_COLORS="di=<value>" eza --color=always -1 -d d.
    [TestMethod]
    [DataRow("31", "[31m")]
    [DataRow("31;xyz", "[31m")]
    [DataRow("38;5;100", "[38;5;100m")]
    [DataRow("38;2;1;2;3", "[38;2;1;2;3m")]
    [DataRow("48;2;1;2;3", "[48;2;1;2;3m")]
    [DataRow("48;5;9", "[48;5;9m")]
    [DataRow("1;0;32", "[1;32m")]
    [DataRow("32;0", "[32m")]
    [DataRow("01;034", "[1;34m")]
    [DataRow("0031", "[31m")]
    [DataRow("31;;1", "[1;31m")]
    [DataRow(";31", "[31m")]
    [DataRow("30;31", "[31m")]
    [DataRow("31;32;1;1", "[1;32m")]
    [DataRow("100;107;90", "[107;90m")]
    [DataRow("91;101", "[101;91m")]
    [DataRow("38;3;1", "[1;3m")]
    [DataRow("38;5;7;1", "[1;38;5;7m")]
    [DataRow("38;5;7;48;5;8", "[48;5;8;38;5;7m")]
    [DataRow("38;5;300;1", "[1m")]
    [DataRow("38;2;1;2;300;1", "[1m")]
    [DataRow("38;5;09", "[38;5;9m")]
    [DataRow("38;2;01;2;3", "[38;2;1;2;3m")]
    [DataRow("038;5;7", "[38;5;7m")]
    [DataRow("5;7;8;9;2", "[2;5;7;8;9m")]
    [DataRow("4;xyz;32", "[4;32m")]
    [DataRow("1;38;5;x;32", "[1;32m")]
    [DataRow("38;5;;3", "[3m")]
    [DataRow("31;38;5;300", "[31m")]
    [DataRow("38;6;1", "[1m")]
    [DataRow("38;05;7", "[5;7m")]
    [DataRow("38;02;1;2;3", "[1;2;3m")]
    [DataRow("48;5;7;1", "[1;48;5;7m")]
    public void Parse_GivesTheMeasuredPrefix(string value, string expected)
    {
        AnsiStyle style = SgrValueParser.Parse(value);

        Assert.AreEqual(Escape + expected, style.Prefix);
    }

    // Each of these left the directory bare on eza 0.23.5.
    [TestMethod]
    [DataRow("xyz")]
    [DataRow("38;5;300")]
    [DataRow("38;5")]
    [DataRow("0")]
    [DataRow("00")]
    [DataRow("39")]
    [DataRow("49")]
    [DataRow("6")]
    [DataRow("21")]
    [DataRow(" 31")]
    [DataRow("31 ")]
    [DataRow("+31")]
    [DataRow("4294967327")]
    [DataRow("256")]
    [DataRow("38;5;-1")]
    [DataRow("38;2;256;0;0")]
    [DataRow("38;2;1;2")]
    [DataRow("38")]
    [DataRow("48")]
    public void Parse_WithNoUsableCode_IsPlain(string value)
    {
        AnsiStyle style = SgrValueParser.Parse(value);

        Assert.IsTrue(style.IsPlain);
        Assert.AreEqual("d", style.Paint("d"));
    }

    [TestMethod]
    public void Parse_WithNull_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => SgrValueParser.Parse(null!));
}
