namespace Snip.Gdu.Report.Text.Colour;

/// <summary>fatih/color's bold escapes as gdu 6.0.0 wrote them to a pseudo-terminal.</summary>
[TestClass]
public sealed class BoldColourTextTests
{
    [TestMethod]
    public void Escaped_EachColour_WrapsTextInItsBoldEscapeAndReset()
    {
        BoldColourText colours = BoldColourText.Escaped;

        string painted = colours.Orange("o") + colours.Red("r") + colours.Blue("b");

        Assert.AreEqual("\u001b[33;1mo\u001b[0;22m\u001b[31;1mr\u001b[0;22m\u001b[34;1mb\u001b[0;22m", painted);
    }

    [TestMethod]
    public void Plain_EachColour_ReturnsTheTextAlone()
    {
        BoldColourText colours = BoldColourText.Plain;

        string painted = colours.Orange("o") + colours.Red("r") + colours.Blue("b");

        Assert.AreEqual("orb", painted);
    }


    /// <summary>Each pair as gdu 6.0.0 took it on a pseudo-terminal; an empty NO_COLOR counts as unset.</summary>
    [TestMethod]
    [DataRow(null, null, true)]
    [DataRow(null, "xterm-256color", true)]
    [DataRow(null, "", true)]
    [DataRow(null, "DUMB", true)]
    [DataRow(null, "dumb", false)]
    [DataRow("", "xterm-256color", true)]
    [DataRow("1", "xterm-256color", false)]
    [DataRow("0", "xterm-256color", false)]
    public void FromEnvironment_NoColorAndTerm_DecideWhetherEscapesAreWritten(string? noColor, string? term, bool writesEscapes)
    {
        BoldColourText colours = BoldColourText.FromEnvironment(name => name switch { "NO_COLOR" => noColor, "TERM" => term, _ => null });

        Assert.AreSame(writesEscapes ? BoldColourText.Escaped : BoldColourText.Plain, colours);
        Assert.AreEqual(writesEscapes, colours.WritesEscapes);
    }
}
