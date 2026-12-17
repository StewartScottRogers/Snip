namespace Snip.Bat.Themes.Engine;

[TestClass]
public sealed class TrueColourDetectionTests
{
    [TestMethod]
    [DataRow("truecolor", true)]
    [DataRow("24bit", true)]
    [DataRow("", false)]
    [DataRow(null, false)]
    [DataRow("TrueColor", false)]
    public void IsTrueColour_ColorTerm_MatchesBat0270(string? colorTerm, bool expected)
    {
        bool trueColour = TrueColourDetection.IsTrueColour(colorTerm);

        Assert.AreEqual(expected, trueColour);
    }
}
