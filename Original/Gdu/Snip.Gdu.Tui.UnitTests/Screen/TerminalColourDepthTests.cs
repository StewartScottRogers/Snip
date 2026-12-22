namespace Snip.Gdu.Tui.Screen;

[TestClass]
public sealed class TerminalColourDepthTests
{
    [TestMethod]
    [DataRow(true, "", "TrueColour")]
    [DataRow(false, "", "Palette256")]
    [DataRow(false, "TERM=xterm-256color", "Palette256")]
    [DataRow(false, "TERM=xterm-truecolor", "TrueColour")]
    [DataRow(false, "COLORTERM=truecolor", "TrueColour")]
    [DataRow(false, "COLORTERM=24bit", "TrueColour")]
    [DataRow(false, "COLORTERM=24-bit", "TrueColour")]
    [DataRow(false, "TCELL_TRUECOLOR=enable", "TrueColour")]
    [DataRow(true, "TCELL_TRUECOLOR=disable", "Palette256")]
    [DataRow(true, "NO_COLOR=1", "None")]
    [DataRow(true, "NO_COLOR=", "TrueColour")]
    public void From_DecidesAsTcell(bool isWindows, string setting, string expected)
    {
        string[] parts = setting.Split('=');

        ColourDepth depth = TerminalColourDepth.From(isWindows, name => name == parts[0] ? parts[1] : null);

        Assert.AreEqual(expected, depth.ToString());
    }
}
