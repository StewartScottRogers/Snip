using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Arguments.UnitTests.Parsing;

/// <summary>Pins _colorize.can_colorize of CPython 3.14.11 (Lib/_colorize.py lines 275-317) and decolor.</summary>
[TestClass]
public sealed class HelpThemeTests
{
    [TestMethod]
    [DataRow("PYTHON_COLORS", "0", true, false, DisplayName = "PYTHON_COLORS=0")]
    [DataRow("PYTHON_COLORS", "1", false, true, DisplayName = "PYTHON_COLORS=1")]
    [DataRow("NO_COLOR", "1", true, false, DisplayName = "NO_COLOR")]
    [DataRow("NO_COLOR", "", true, true, DisplayName = "empty NO_COLOR")]
    [DataRow("FORCE_COLOR", "1", false, true, DisplayName = "FORCE_COLOR")]
    [DataRow("TERM", "dumb", true, false, DisplayName = "TERM=dumb")]
    [DataRow("TERM", "xterm", false, false, DisplayName = "not a terminal")]
    public void For_Environment_ColoursAsCanColorize(string name, string value, bool terminal, bool coloured)
    {
        ArgumentParserConsole console = new(variable => variable == name ? value : null, terminal, 0);

        HelpTheme theme = HelpTheme.For(console);

        Assert.AreSame(coloured ? HelpTheme.Coloured : HelpTheme.Plain, theme);
    }

    [TestMethod]
    public void Decolor_Theme_RemovesColoursOnlyWhenColoured()
    {
        string text = "\u001b[1;32m-x\u001b[0m";

        Assert.AreEqual("-x", HelpTheme.Coloured.Decolor(text));
        Assert.AreEqual(text, HelpTheme.Plain.Decolor(text));
    }
}
