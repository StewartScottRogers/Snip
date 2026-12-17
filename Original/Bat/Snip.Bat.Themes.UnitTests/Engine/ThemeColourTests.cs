namespace Snip.Bat.Themes.Engine;

[TestClass]
public sealed class ThemeColourTests
{
    [TestMethod]
    [DataRow("#102030", 16, 32, 48, 255)]
    [DataRow("#A0b0C0", 160, 176, 192, 255)]
    [DataRow("#abc", 10, 11, 12, 255)]
    [DataRow("#01000000", 1, 0, 0, 0)]
    [DataRow("#00000001", 0, 0, 0, 1)]
    public void TryParse_Colour_ReadsComponentsAsSyntectDoes(string text, int red, int green, int blue, int alpha)
    {
        bool parsed = ThemeColour.TryParse(text, out ThemeColour colour);

        Assert.IsTrue(parsed);
        Assert.AreEqual(new ThemeColour((byte)red, (byte)green, (byte)blue, (byte)alpha), colour);
    }

    [TestMethod]
    [DataRow("102030")]
    [DataRow("#12345")]
    [DataRow("#12g")]
    [DataRow("#")]
    [DataRow("")]
    public void TryParse_NotAColour_Fails(string text)
    {
        bool parsed = ThemeColour.TryParse(text, out ThemeColour colour);

        Assert.IsFalse(parsed);
        Assert.AreEqual(default, colour);
    }
}
