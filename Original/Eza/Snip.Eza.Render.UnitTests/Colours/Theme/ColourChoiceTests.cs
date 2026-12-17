using Snip.Eza.Render.Colours.Theme;

namespace Snip.Eza.Render.UnitTests.Colours.Theme;

[TestClass]
public sealed class ColourChoiceTests
{
    [TestMethod]
    [DataRow(ColourWhen.Always, null, false, true)]
    [DataRow(ColourWhen.Always, "1", false, true)]
    [DataRow(ColourWhen.Always, "1", true, true)]
    [DataRow(ColourWhen.Never, null, true, false)]
    [DataRow(ColourWhen.Never, null, false, false)]
    [DataRow(ColourWhen.Auto, null, true, true)]
    [DataRow(ColourWhen.Auto, null, false, false)]
    [DataRow(ColourWhen.Auto, "1", true, false)]
    [DataRow(ColourWhen.Auto, "", true, false)]
    [DataRow(ColourWhen.Auto, "0", true, false)]
    [DataRow(ColourWhen.Auto, "1", false, false)]
    public void ShouldColour_WhenNoColourAndTerminal_MatchesEza(ColourWhen when, string? noColour, bool outputIsTerminal, bool expected)
    {
        bool colour = ColourChoice.ShouldColour(when, noColour, outputIsTerminal);

        Assert.AreEqual(expected, colour);
    }
}
