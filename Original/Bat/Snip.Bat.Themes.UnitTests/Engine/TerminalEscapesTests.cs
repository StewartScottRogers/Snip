namespace Snip.Bat.Themes.Engine;

[TestClass]
public sealed class TerminalEscapesTests
{
    private const string Escape = "\u001b";

    private static readonly ThemeHighlighter Probe = new(TestThemes.Read(TestThemes.ProbeTheme));

    // Each row is a line of `bat -f --style=plain --theme=Sel --italic-text=<always|never>` measured from bat 0.27.0,
    // with COLORTERM=truecolor (24-bit) or empty (8-bit).
    [TestMethod]
    [DataRow("meta.block.sel keyword.control.sel", true, true, "[38;2;34;0;0m")]
    [DataRow("string.quoted.sel", true, true, "[38;2;102;0;0m")]
    [DataRow("markup.bold.sel", true, true, "[1;38;2;16;32;48m")]
    [DataRow("markup.italic.sel", true, true, "[3;38;2;16;32;48m")]
    [DataRow("markup.italic.sel", true, false, "[38;2;16;32;48m")]
    [DataRow("markup.underline.sel", true, true, "[4;38;2;16;32;48m")]
    [DataRow("markup.both.sel", true, true, "[1;3;4;38;2;153;0;0m")]
    [DataRow("markup.both.sel", true, false, "[1;4;38;2;153;0;0m")]
    [DataRow("ansi.red.sel", true, true, "[31m")]
    [DataRow("ansi.fixed.sel", true, true, "[38;5;12m")]
    [DataRow("ansi.red.sel", false, true, "[31m")]
    [DataRow("ansi.fixed.sel", false, true, "[38;5;12m")]
    [DataRow("keyword.control.sel", false, true, "[38;5;232m")]
    [DataRow("string.quoted.sel", false, true, "[38;5;52m")]
    [DataRow("comment.line.sel", false, true, "[38;5;88m")]
    [DataRow("meta.block.sel keyword.other.sel", false, true, "[38;5;88m")]
    [DataRow("markup.bold.sel", false, true, "[1;38;5;234m")]
    [DataRow("markup.italic.sel", false, true, "[3;38;5;234m")]
    [DataRow("markup.both.sel", false, true, "[1;3;4;38;5;88m")]
    public void Paint_ProbeTheme_WritesTheBytesBat0270Writes(string scopes, bool trueColour, bool italics, string prefix)
    {
        ThemeStyle style = Probe.StyleFor(TestThemes.Stack("source.sel " + scopes));

        string painted = TerminalEscapes.Paint(style, "s1", trueColour, coloured: true, italics, background: null);

        Assert.AreEqual(Escape + prefix + "s1" + Escape + "[0m", painted);
    }

    [TestMethod]
    public void Paint_TerminalDefaultForeground_WritesTheBareText()
    {
        ThemeStyle style = Probe.StyleFor(TestThemes.Stack("source.sel ansi.default.sel"));

        string painted = TerminalEscapes.Paint(style, "s11", trueColour: true, coloured: true, italics: true, background: null);

        Assert.AreEqual("s11", painted);
    }

    [TestMethod]
    public void Paint_Background_IsWrittenAfterTheAttributesAndBeforeTheForeground()
    {
        ThemeStyle style = Probe.StyleFor(TestThemes.Stack("source.sel markup.bold.sel"));

        string painted = TerminalEscapes.Paint(style, "s7", trueColour: true, coloured: true, italics: false, new ThemeColour(32, 48, 64, 255));
        string named = TerminalEscapes.Paint(style, "s7", trueColour: true, coloured: true, italics: false, new ThemeColour(1, 0, 0, 0));

        Assert.AreEqual(Escape + "[1;48;2;32;48;64;38;2;16;32;48ms7" + Escape + "[0m", painted);
        Assert.AreEqual(Escape + "[1;41;38;2;16;32;48ms7" + Escape + "[0m", named);
    }

    [TestMethod]
    public void Paint_ColourOff_WritesOnlyTheBackground()
    {
        ThemeStyle style = Probe.StyleFor(TestThemes.Stack("source.sel markup.bold.sel"));

        string plain = TerminalEscapes.Paint(style, "a", trueColour: true, coloured: false, italics: true, background: null);
        string highlighted = TerminalEscapes.Paint(style, "a", trueColour: false, coloured: false, italics: true, new ThemeColour(9, 0, 0, 0));

        Assert.AreEqual("a", plain);
        Assert.AreEqual(Escape + "[48;5;9ma" + Escape + "[0m", highlighted);
    }

    [TestMethod]
    public void Paint_EmptyText_StaysEmpty()
    {
        string painted = TerminalEscapes.Paint(Probe.DefaultStyle, string.Empty, trueColour: true, coloured: true, italics: true, background: null);

        Assert.AreEqual(string.Empty, painted);
    }

    [TestMethod]
    public void ColourCode_MonokaiExtendedText_IsTheBytesBat0270Writes()
    {
        ThemeColour text = new(248, 248, 242, 255);

        Assert.AreEqual("38;2;248;248;242", TerminalEscapes.ColourCode(text, trueColour: true, 30, "38"));
        Assert.AreEqual("38;5;231", TerminalEscapes.ColourCode(text, trueColour: false, 30, "38"));
    }
}
