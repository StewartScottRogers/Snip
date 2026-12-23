namespace Snip.Gdu.Tui.Screen;

[TestClass]
public sealed class NamedColourTests
{
    [TestMethod]
    [DataRow("black", 0)]
    [DataRow("green", 2)]
    [DataRow("gray", 8)]
    [DataRow("grey", 8)]
    [DataRow("red", 9)]
    [DataRow("white", 15)]
    public void Find_OneOfTheFirstSixteen_IsThePalettes(string name, int entry) =>
        Assert.AreEqual(TerminalColour.Palette(entry), NamedColour.Find(name));

    [TestMethod]
    [DataRow("aliceblue", 0xF0F8FF)]
    [DataRow("orange", 0xFFA500)]
    [DataRow("lightslategrey", 0x778899)]
    [DataRow("yellowgreen", 0x9ACD32)]
    [DataRow("#a0B1c2", 0xA0B1C2)]
    public void Find_AnotherNameOrDigits_IsRedGreenAndBlue(string name, int rgb) =>
        Assert.AreEqual(TerminalColour.Rgb(rgb), NamedColour.Find(name));

    [TestMethod]
    [DataRow("")]
    [DataRow("-")]
    [DataRow("Red")]
    [DataRow("nosuch")]
    [DataRow("a123456")]
    [DataRow("#12345")]
    [DataRow("#1234567")]
    [DataRow("#12345g")]
    [DataRow("# 12345")]
    [DataRow("\e[31mX")]
    public void Find_AnythingElse_IsTheTerminalsOwn(string name) => Assert.AreEqual(default, NamedColour.Find(name));
}
