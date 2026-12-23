using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Widgets;

[TestClass]
public sealed class HelpBoxTests
{
    private int closed;

    [TestMethod]
    [DataRow('q', true, 1)]
    [DataRow('?', true, 1)]
    [DataRow('Q', false, 0)]
    [DataRow('j', true, 0)]
    public void Press_Characters_CloseItOrQuitOrScroll(char key, bool isTaken, int closings)
    {
        Assert.AreEqual(isTaken, NewBox().Press(KeyPress.Typed(key)));
        Assert.AreEqual(closings, closed);
    }

    [TestMethod]
    [DataRow(nameof(KeyKind.Escape), true, 1)]
    [DataRow(nameof(KeyKind.Interrupt), false, 0)]
    public void Press_EscapeCloses_AndCtrlCIsNotItsKey(string key, bool isTaken, int closings)
    {
        Assert.AreEqual(isTaken, NewBox().Press(new KeyPress(Enum.Parse<KeyKind>(key))));
        Assert.AreEqual(closings, closed);
    }

    [TestMethod]
    public void Draw_ShowsTheHelp()
    {
        ScreenBuffer screen = new(90, 50);

        NewBox().Draw(screen);

        Assert.Contains(" gdu help ", string.Join('\n', SessionDriver.Rows(screen)));
    }

    private HelpBox NewBox() => new(new TuiTheme(useColours: true), new GduTuiOptions(), () => closed++);
}
