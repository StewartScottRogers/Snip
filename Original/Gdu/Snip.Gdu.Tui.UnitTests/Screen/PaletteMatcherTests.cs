namespace Snip.Gdu.Tui.Screen;

[TestClass]
public sealed class PaletteMatcherTests
{
    [TestMethod]
    [DataRow(0x000000, 0)]
    [DataRow(0xFFFFFF, 15)]
    [DataRow(0x2479D0, 32)]
    [DataRow(0x959595, 246)]
    [DataRow(0x5F87AF, 67)]
    public void Nearest_IsTheFirstNearestEntry(int rgb, int expected) =>
        Assert.AreEqual(expected, PaletteMatcher.Nearest(rgb));

    [TestMethod]
    [DataRow(9, 0xFF0000)]
    [DataRow(16, 0x000000)]
    [DataRow(110, 0x87AFD7)]
    [DataRow(232, 0x080808)]
    [DataRow(255, 0xEEEEEE)]
    public void RgbOf_IsXtermsValue(int entry, int expected) =>
        Assert.AreEqual(expected, PaletteMatcher.RgbOf(entry));

    [TestMethod]
    public void IsNearerBlack_TakesPaletteEntriesAndValues()
    {
        Assert.IsTrue(PaletteMatcher.IsNearerBlack(TerminalColour.Palette(4)));
        Assert.IsFalse(PaletteMatcher.IsNearerBlack(TerminalColour.Rgb(0xE0E0E0)));
    }
}
