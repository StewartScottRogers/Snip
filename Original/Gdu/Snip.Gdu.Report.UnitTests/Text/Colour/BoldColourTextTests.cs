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
}
