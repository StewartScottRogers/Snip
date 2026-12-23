namespace Snip.Bat.Themes.Selection;

[TestClass]
public sealed class TerminalColourTests
{
    // The xterm-color crate's own cases, and its bounds.
    [TestMethod]
    [DataRow("rgb:f/e/d", 0xffff, 0xeeee, 0xdddd)]
    [DataRow("rgb:11/aa/ff", 0x1111, 0xaaaa, 0xffff)]
    [DataRow("rgb:f/ed1/cb23", 0xffff, 0xed1d, 0xcb23)]
    [DataRow("rgba:0000/0000/4443/cccc", 0, 0, 0x4443)]
    [DataRow("#1Af", 0x1000, 0xa000, 0xf000)]
    [DataRow("#11aaff", 0x1100, 0xaa00, 0xff00)]
    [DataRow("#123456789ABC", 0x1234, 0x5678, 0x9abc)]
    public void Parse_ColourString_GivesItsChannels(string text, int red, int green, int blue)
    {
        Assert.AreEqual(new TerminalColour((ushort)red, (ushort)green, (ushort)blue), TerminalColour.Parse(text));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("red")]
    [DataRow("cmyk:f/f/f/f")]
    [DataRow("rgb:")]
    [DataRow("rgb:f/f")]
    [DataRow("rgb:f/f/f/f")]
    [DataRow("rgb:f//f")]
    [DataRow("rgb:f/g/f")]
    [DataRow("rgb:ffff/ffff/fffff")]
    [DataRow("rgba:f/f/f")]
    [DataRow("#")]
    [DataRow("#1234")]
    [DataRow("#123456789ABCDEF")]
    public void Parse_AnythingElse_GivesNull(string text)
    {
        Assert.IsNull(TerminalColour.Parse(text));
    }

    [TestMethod]
    public void PerceivedLightness_RunsFromBlackToWhite()
    {
        Assert.AreEqual(0f, new TerminalColour(0, 0, 0).PerceivedLightness);
        Assert.AreEqual(1f, new TerminalColour(ushort.MaxValue, ushort.MaxValue, ushort.MaxValue).PerceivedLightness);
        Assert.AreEqual(0.5339f, new TerminalColour(0x7fff, 0x7fff, 0x7fff).PerceivedLightness, 0.001f);
    }
}
