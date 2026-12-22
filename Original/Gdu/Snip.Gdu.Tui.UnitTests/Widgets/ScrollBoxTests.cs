using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Widgets;

[TestClass]
public sealed class ScrollBoxTests
{
    private readonly ScrollBox box = new(new TuiTheme(useColours: true), " title ", [.. Enumerable.Range(0, 9).Select(number => new StyledText().Append($"line {number}", default))]);

    [TestMethod]
    [DataRow("", "line 0")]
    [DataRow("jj", "line 2")]
    [DataRow("jjk", "line 1")]
    [DataRow("G", "line 5")]
    [DataRow("Gg", "line 0")]
    [DataRow("k", "line 0")]
    [DataRow("GjZ", "line 5")]
    public void Press_MovementKeys_Scroll(string keys, string expectedFirst)
    {
        Draw(10);
        foreach (char key in keys)
        {
            box.Press(KeyPress.Typed(key));
            Draw(10);
        }

        Assert.Contains($"║  {expectedFirst} ", Draw(10)[3]);
    }

    [TestMethod]
    public void Press_PageKeys_ScrollByWhatIsShown()
    {
        Draw(10);

        box.Press(new KeyPress(KeyKind.PageDown));
        string after = Draw(10)[3];
        box.Press(new KeyPress(KeyKind.PageUp));

        Assert.Contains("line 4", after);
        Assert.Contains("line 0", Draw(10)[3]);
    }

    [TestMethod]
    public void Draw_TinyTerminal_ShowsNoText() => Assert.DoesNotContain("line", string.Concat(Draw(4)));

    private string[] Draw(int rows)
    {
        ScreenBuffer screen = new(90, rows);
        box.Draw(screen);
        return SessionDriver.Rows(screen);
    }
}
