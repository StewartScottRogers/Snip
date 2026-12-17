using Snip.Eza.Render.Grid;

namespace Snip.Eza.Render.UnitTests.Grid;

/// <summary>Pins <see cref="GridLayout"/> to the bytes eza 0.23.5 printed for the same names and width.</summary>
[TestClass]
public sealed class GridLayoutTests
{
    private static readonly string[] ThirteenNames = ["a", "bb", "ccc", "dddd", "eeeee", "f", "gg", "hhhhhhhhhh", "i", "jjjjjjj", "k", "llll", "mm"];

    private static readonly string[] NineNames = ["aa", "bbbb", "c", "dd", "e", "ffffff", "g", "h", "iii"];

    private static readonly string[] TwoLongNames = ["a", "b", "cccccccccc", "dddddddddd", "e", "f", "g", "h"];

    [TestMethod]
    public void Render_EzaFixtureDownAtTwenty_FillsDownThenAcross()
    {
        string text = GridLayout.Render(Cells("a.txt", "big.bin", "src"), GridDirection.Down, 20);

        Assert.AreEqual("a.txt    src\nbig.bin\n", text);
    }

    [TestMethod]
    public void Render_EzaFixtureAcrossAtTwenty_FillsAcrossThenDown()
    {
        string text = GridLayout.Render(Cells("a.txt", "big.bin", "src"), GridDirection.Across, 20);

        Assert.AreEqual("a.txt  big.bin\nsrc\n", text);
    }

    [TestMethod]
    public void Render_EzaFixtureAtTwentyFive_UsesOneLineOnlyWhenWidestCellsFit()
    {
        string atTwentyFour = GridLayout.Render(Cells("a.txt", "big.bin", "src"), GridDirection.Down, 24);
        string atTwentyFive = GridLayout.Render(Cells("a.txt", "big.bin", "src"), GridDirection.Down, 25);

        Assert.AreEqual("a.txt    src\nbig.bin\n", atTwentyFour);
        Assert.AreEqual("a.txt  big.bin  src\n", atTwentyFive);
    }

    [TestMethod]
    public void Render_ThirteenNamesDownAtTwentyFive_PadsEachColumnToItsWidestCell()
    {
        string text = GridLayout.Render(Cells(ThirteenNames), GridDirection.Down, 25);

        Assert.AreEqual("a      f           k\nbb     gg          llll\nccc    hhhhhhhhhh  mm\ndddd   i\neeeee  jjjjjjj\n", text);
    }

    [TestMethod]
    public void Render_ThirteenNamesDownAtEighty_KeepsTwoLinesThoughOneLineOfNamesWouldFit()
    {
        string text = GridLayout.Render(Cells(ThirteenNames), GridDirection.Down, 80);

        Assert.AreEqual("a   ccc   eeeee  gg          i        k     mm\nbb  dddd  f      hhhhhhhhhh  jjjjjjj  llll\n", text);
    }

    [TestMethod]
    public void Render_ThirteenNamesDownAtFifteen_FallsBackToOneColumn()
    {
        string text = GridLayout.Render(Cells(ThirteenNames), GridDirection.Down, 15);

        Assert.AreEqual(string.Join(string.Empty, ThirteenNames.Select(name => name + "\n")), text);
    }

    [TestMethod]
    public void Render_ThirteenNamesAcrossAtForty_FillsRowsThenDown()
    {
        string text = GridLayout.Render(Cells(ThirteenNames), GridDirection.Across, 40);

        Assert.AreEqual("a  bb    ccc         dddd  eeeee\nf  gg    hhhhhhhhhh  i     jjjjjjj\nk  llll  mm\n", text);
    }

    [TestMethod]
    public void Render_ThirteenNamesAcrossAtThirty_FillsRowsThenDown()
    {
        string text = GridLayout.Render(Cells(ThirteenNames), GridDirection.Across, 30);

        Assert.AreEqual("a        bb          ccc\ndddd     eeeee       f\ngg       hhhhhhhhhh  i\njjjjjjj  k           llll\nmm\n", text);
    }

    [TestMethod]
    public void Render_NineNamesAcrossAtTwenty_PrefersMostColumnsForFewestLines()
    {
        string text = GridLayout.Render(Cells(NineNames), GridDirection.Across, 20);

        Assert.AreEqual("aa   bbbb    c  dd\ne    ffffff  g  h\niii\n", text);
    }

    [TestMethod]
    public void Render_NineNamesDownAtSixtyNineAndSeventy_NeedsSeventyForOneLine()
    {
        string atSixtyNine = GridLayout.Render(Cells(NineNames), GridDirection.Down, 69);
        string atSeventy = GridLayout.Render(Cells(NineNames), GridDirection.Down, 70);

        Assert.AreEqual("aa    c   e       g  iii\nbbbb  dd  ffffff  h\n", atSixtyNine);
        Assert.AreEqual("aa  bbbb  c  dd  e  ffffff  g  h  iii\n", atSeventy);
    }

    [TestMethod]
    public void Render_TwoLongNamesDownAtNineteen_SkipsAWiderGridWithMoreLines()
    {
        string text = GridLayout.Render(Cells(TwoLongNames), GridDirection.Down, 19);

        Assert.AreEqual("a  cccccccccc  e  g\nb  dddddddddd  f  h\n", text);
    }

    [TestMethod]
    public void Render_TwoLongNamesDownAtThirteen_UsesTwoColumns()
    {
        string text = GridLayout.Render(Cells(TwoLongNames), GridDirection.Down, 13);

        Assert.AreEqual("a           e\nb           f\ncccccccccc  g\ndddddddddd  h\n", text);
    }

    [TestMethod]
    public void Render_TwoLongNamesAcrossAtTwenty_FallsBackToOneColumn()
    {
        string text = GridLayout.Render(Cells(TwoLongNames), GridDirection.Across, 20);

        Assert.AreEqual("a\nb\ncccccccccc\ndddddddddd\ne\nf\ng\nh\n", text);
    }

    [TestMethod]
    public void Render_LongNamesAcrossAtTwenty_PutsAsManyCellsInARowAsFit()
    {
        string text = GridLayout.Render(Cells("aaaaaaaaaa", "b", "c", "d", "eeeeeeeeee", "f", "g", "h", "i"), GridDirection.Across, 20);

        Assert.AreEqual("aaaaaaaaaa  b  c  d\neeeeeeeeee  f  g  h\ni\n", text);
    }

    [TestMethod]
    public void Render_TwoShortNamesAtThreeAndFour_NeedsFourForOneLine()
    {
        string atThree = GridLayout.Render(Cells("a", "b"), GridDirection.Down, 3);
        string atFour = GridLayout.Render(Cells("a", "b"), GridDirection.Down, 4);

        Assert.AreEqual("a\nb\n", atThree);
        Assert.AreEqual("a  b\n", atFour);
    }

    [TestMethod]
    public void Render_OneCellWiderThanTheWidth_PrintsItAlone()
    {
        string text = GridLayout.Render(Cells("a.txt"), GridDirection.Down, 0);

        Assert.AreEqual("a.txt\n", text);
    }

    [TestMethod]
    public void Render_NoCells_PrintsNothing()
    {
        string text = GridLayout.Render([], GridDirection.Down, 80);

        Assert.AreEqual(string.Empty, text);
    }

    [TestMethod]
    public void Render_CellWithEscapes_PadsByDisplayWidthNotTextLength()
    {
        GridCell[] cells = [new("\u001b[1;34msrc\u001b[0m", 3), new("a", 1), new("b", 1)];

        string text = GridLayout.Render(cells, GridDirection.Down, 6);

        Assert.AreEqual("\u001b[1;34msrc\u001b[0m  b\na\n", text);
    }

    [TestMethod]
    public void Render_MaximumWidth_FitsEverythingOnOneLine()
    {
        string text = GridLayout.Render(Cells(NineNames), GridDirection.Across, ulong.MaxValue);

        Assert.AreEqual("aa  bbbb  c  dd  e  ffffff  g  h  iii\n", text);
    }

    private static GridCell[] Cells(params string[] names) => [.. names.Select(name => new GridCell(name, name.Length))];
}
