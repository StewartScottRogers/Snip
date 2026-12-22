namespace Snip.Gdu.Tui.Screen;

[TestClass]
public sealed class ScreenBufferTests
{
    private static readonly CellStyle Bold = new(default, IsBold: true);

    [TestMethod]
    public void Put_PastTheEdgesOrTheWidth_IsCutOff()
    {
        ScreenBuffer screen = new(4, 2);

        screen.Put(0, -1, new StyledText().Append("abc", default), 3);
        screen.Put(1, 2, new StyledText().Append("xyz", default), 3);
        screen.Put(2, 0, new StyledText().Append("below", default), 5);
        screen.Put(-1, 0, new StyledText().Append("above", default), 5);

        Assert.AreSequenceEqual(["bc", "  xy"], SessionDriver.Rows(screen));
    }

    [TestMethod]
    public void Put_AWideCharacter_TakesTwoCellsOrNone()
    {
        ScreenBuffer screen = new(4, 1);

        screen.Put(0, 0, new StyledText().Append("界界", Bold), 3);

        Assert.AreEqual(new ScreenCell("界", 2, Bold), screen[0, 0]);
        Assert.AreEqual(new ScreenCell(string.Empty, 0, Bold), screen[0, 1]);
        Assert.AreEqual(ScreenCell.Space(default), screen[0, 2]);
    }

    [TestMethod]
    public void Restyle_KeepsTheTextAndIgnoresWhatIsOutside()
    {
        ScreenBuffer screen = new(2, 1);
        screen.Put(0, 0, new StyledText().Append("ab", default), 2);

        screen.Restyle(new ScreenArea(0, 1, 1, 5), Bold);

        Assert.AreEqual(new ScreenCell("a", 1, default), screen[0, 0]);
        Assert.AreEqual(new ScreenCell("b", 1, Bold), screen[0, 1]);
    }
}
