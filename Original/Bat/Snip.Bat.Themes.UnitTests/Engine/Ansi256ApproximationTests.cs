namespace Snip.Bat.Themes.Engine;

[TestClass]
public sealed class Ansi256ApproximationTests
{
    // Colours whose 8-bit index was measured from bat 0.27.0 with COLORTERM empty and that the approximation matches.
    [TestMethod]
    [DataRow(0x00, 0x00, 0x00, 16)]
    [DataRow(0x22, 0x00, 0x00, 232)]
    [DataRow(0x66, 0x00, 0x00, 52)]
    [DataRow(0x77, 0x00, 0x00, 88)]
    [DataRow(0x10, 0x20, 0x30, 234)]
    [DataRow(0xf8, 0xf8, 0xf2, 231)]
    [DataRow(0xff, 0xff, 0xff, 231)]
    public void FromRgb_MeasuredColour_IsTheIndexBat0270Writes(int red, int green, int blue, int expected)
    {
        byte index = Ansi256Approximation.FromRgb((byte)red, (byte)green, (byte)blue);

        Assert.AreEqual(expected, index);
    }

    [TestMethod]
    [DataRow(16, 0, 0, 0)]
    [DataRow(67, 95, 135, 175)]
    [DataRow(231, 255, 255, 255)]
    [DataRow(232, 8, 8, 8)]
    [DataRow(255, 238, 238, 238)]
    public void PaletteColour_Index_IsXtermsColour(int index, int red, int green, int blue)
    {
        (int Red, int Green, int Blue) colour = Ansi256Approximation.PaletteColour(index);

        Assert.AreEqual((red, green, blue), colour);
    }
}
