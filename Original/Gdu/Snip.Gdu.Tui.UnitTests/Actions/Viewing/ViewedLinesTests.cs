using Snip.Gdu.Tui.Input;

namespace Snip.Gdu.Tui.Actions.Viewing;

[TestClass]
public sealed class ViewedLinesTests
{
    [TestMethod]
    [DataRow("", "line 1")]
    [DataRow("djjk", "line 2")]
    [DataRow("k", "line 1")]
    [DataRow("G", "line 97")]
    [DataRow("Gj", "line 97")]
    [DataRow("Gk", "line 96")]
    [DataRow("Gg", "line 1")]
    [DataRow("v", "line 6")]
    [DataRow("vv^", "line 6")]
    [DataRow("Gvjx", "line 97")]
    public void Move_Keys_ScrollAsTviewDoes(string moves, string expectedFirst)
    {
        ViewedLines lines = Showing(100);

        foreach (char move in moves)
        {
            lines.Move(MovementOf(move));
        }

        Assert.AreEqual(expectedFirst, Shown(lines)[0]);
    }

    [TestMethod]
    public void Draw_FewerLinesThanRows_IsThoseLines()
    {
        ViewedLines lines = Showing(3);

        CollectionAssert.AreEqual((string[])["line 1", "line 2", "line 3"], Shown(lines));
    }

    [TestMethod]
    public void Draw_NoLines_HasNoRows()
    {
        ViewedLines lines = new();
        lines.Resize(20, 5);
        lines.Add([]);

        Assert.IsEmpty(Shown(lines));
        Assert.IsFalse(lines.IsCutOffAbove);
    }

    [TestMethod]
    public void Add_WhileAtTheEnd_FollowsIt()
    {
        ViewedLines lines = Showing(10);
        lines.Move(Movement.Last);

        lines.Add(["more"]);

        Assert.AreEqual("more", Shown(lines)[^1]);
    }

    [TestMethod]
    public void Add_BeforeTheSizeIsKnown_WrapsNothing()
    {
        ViewedLines lines = new();

        lines.Add(["one"]);

        Assert.IsFalse(lines.IsSized);
        Assert.IsEmpty(Shown(lines));
    }

    [TestMethod]
    public void Resize_Narrower_WrapsAgainAndKeepsTheRowNumber()
    {
        ViewedLines lines = Showing(100);
        lines.Move(Movement.Down);

        lines.Resize(4, 2);
        lines.Resize(4, 3);

        CollectionAssert.AreEqual((string[])[" 1", "line", " 2"], Shown(lines));
    }

    [TestMethod]
    public void IsNearEnd_CountsLinesReadAgainstRowsShownAsGdu()
    {
        ViewedLines lines = Showing(100);

        Assert.IsFalse(lines.IsNearEnd());
        Move(lines, Movement.Down, 75);
        Assert.IsFalse(lines.IsNearEnd());
        Move(lines, Movement.Down, 1);
        Assert.IsTrue(lines.IsNearEnd());
    }

    [TestMethod]
    public void Add_MoreThanIsHeld_LetsGoOfTheFirstLines()
    {
        ViewedLines lines = new(mostHeld: 1000);
        lines.Resize(20, 5);
        lines.Add(Lines(1, 50));

        // Too much is held, but the end is far.
        Move(lines, Movement.Down, 20);
        Assert.IsFalse(lines.IsNearEnd());
        Assert.IsFalse(lines.HasLetGo);

        lines.Move(Movement.Last);
        Assert.IsTrue(lines.IsNearEnd());
        lines.Add(Lines(51, 50));

        Assert.IsTrue(lines.HasLetGo);
        Assert.AreEqual("line 100", Shown(lines)[^1]);
        lines.Move(Movement.First);
        Assert.AreEqual("line 42", Shown(lines)[0]);
        Assert.IsTrue(lines.IsCutOffAbove);
    }

    [TestMethod]
    public void Add_ManyParts_HoldsNoMoreThanItMay()
    {
        ViewedLines lines = new(mostHeld: 1000);
        lines.Resize(20, 5);
        for (int part = 0; part < 100; part++)
        {
            lines.Add(Lines((part * 50) + 1, 50));
            lines.Move(Movement.Last);
        }

        Assert.AreEqual("line 5000", Shown(lines)[^1]);
        lines.Move(Movement.First);
        Assert.AreEqual("line 4942", Shown(lines)[0]);
    }

    [TestMethod]
    public void Add_WhileOnlyTheEmptyRowIsShown_MayLetGoOfAllLines()
    {
        ViewedLines lines = new(mostHeld: 10);
        lines.Resize(20, 1);
        lines.Add(["one", "two"]);
        lines.Move(Movement.Last);
        Assert.IsEmpty(Shown(lines));

        lines.Add(["three"]);
        lines.Move(Movement.First);

        CollectionAssert.AreEqual((string[])["three"], Shown(lines));
    }

    [TestMethod]
    public void Add_TooMuchHeldButNoneAbove_KeepsWhatIsShown()
    {
        ViewedLines lines = new(mostHeld: 10);
        lines.Resize(20, 5);
        lines.Add(["one"]);

        lines.Add(["two"]);

        Assert.IsFalse(lines.HasLetGo);
        Assert.AreEqual("one", Shown(lines)[0]);
    }

    private static Movement MovementOf(char move) => move switch
    {
        'j' => Movement.Down,
        'k' => Movement.Up,
        'v' => Movement.PageDown,
        '^' => Movement.PageUp,
        'g' => Movement.First,
        'G' => Movement.Last,
        _ => Movement.None,
    };

    private static void Move(ViewedLines lines, Movement movement, int times)
    {
        for (; times > 0; times--)
        {
            lines.Move(movement);
        }
    }

    private static ViewedLines Showing(int count)
    {
        ViewedLines lines = new();
        lines.Resize(20, 5);
        lines.Add(Lines(1, count));
        return lines;
    }

    private static string[] Lines(int first, int count) => [.. Enumerable.Range(first, count).Select(number => $"line {number}")];

    private static string[] Shown(ViewedLines lines) => [.. lines.Draw(default).Select(row => string.Concat(row.Cells.Select(cell => cell.Text)))];
}
