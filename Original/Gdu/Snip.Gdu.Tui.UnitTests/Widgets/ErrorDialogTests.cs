using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Widgets;

[TestClass]
public sealed class ErrorDialogTests
{
    private int closed;

    [TestMethod]
    [DataRow(nameof(KeyKind.Enter), true, 1)]
    [DataRow(nameof(KeyKind.Escape), true, 1)]
    [DataRow(nameof(KeyKind.Tab), true, 0)]
    [DataRow(nameof(KeyKind.BackTab), true, 0)]
    [DataRow(nameof(KeyKind.Down), true, 0)]
    [DataRow(nameof(KeyKind.Interrupt), false, 0)]
    public void Press_TakesWhatClosesItAndWhatWouldMoveBelowIt(string key, bool isTaken, int closings)
    {
        Assert.AreEqual(isTaken, NewDialog().Press(new KeyPress(Enum.Parse<KeyKind>(key))));
        Assert.AreEqual(closings, closed);
    }

    [TestMethod]
    public void Press_ACharacter_IsLeftToTheListing() => Assert.IsFalse(NewDialog().Press(KeyPress.Typed('s')));

    [TestMethod]
    public void Draw_ShowsTheTextAndOk()
    {
        ScreenBuffer screen = new(60, 12);

        NewDialog().Draw(screen);

        string shown = string.Join('\n', SessionDriver.Rows(screen));
        Assert.Contains("It broke", shown);
        Assert.Contains("ok", shown);
    }

    private ErrorDialog NewDialog() => new(new TuiTheme(useColours: true), "It broke", () => closed++);
}
