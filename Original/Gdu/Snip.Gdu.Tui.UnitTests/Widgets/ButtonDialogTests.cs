using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Widgets;

[TestClass]
public sealed class ButtonDialogTests
{
    private readonly List<int> closed = [];

    [TestMethod]
    public void Draw_AQuestion_IsGdusModal()
    {
        ScreenBuffer screen = new(100, 20);

        NewDialog("A scan has been running for 3s.\n\nDo you really want to quit gdu and abandon it?").Draw(screen);

        Assert.AreSequenceEqual(
            [
                "╔═════════════════════════════════════════╗",
                "║                                         ║",
                "║     A scan has been running for 3s.     ║",
                "║                                         ║",
                "║   Do you really want to quit gdu and    ║",
                "║               abandon it?               ║",
                "║                                         ║",
                "║    no     yes     don't ask me again    ║",
                "║                                         ║",
                "╚═════════════════════════════════════════╝",
            ],
            SessionDriver.Rows(screen)[5..15].Select(row => row.TrimStart()));
        Assert.AreEqual(new CellStyle(TerminalColour.Palette(0), TerminalColour.Palette(15)), screen[12, 33].Style);
        Assert.AreEqual(new CellStyle(TerminalColour.Palette(15), TerminalColour.Palette(0)), screen[12, 40].Style);
    }

    [TestMethod]
    [DataRow("", 0)]
    [DataRow("l", 1)]
    [DataRow("lll", 0)]
    [DataRow("h", 2)]
    [DataRow("lxh", 0)]
    public void Press_LettersThenEnter_ClosesWithTheChosenButton(string letters, int expected)
    {
        ButtonDialog dialog = NewDialog("?");
        foreach (char letter in letters)
        {
            dialog.Press(KeyPress.Typed(letter));
        }

        dialog.Press(new KeyPress(KeyKind.Enter));

        Assert.AreSequenceEqual([expected], closed);
    }

    [TestMethod]
    [DataRow(nameof(KeyKind.Tab), 1)]
    [DataRow(nameof(KeyKind.Right), 1)]
    [DataRow(nameof(KeyKind.Down), 1)]
    [DataRow(nameof(KeyKind.BackTab), 2)]
    [DataRow(nameof(KeyKind.Left), 2)]
    [DataRow(nameof(KeyKind.Up), 2)]
    public void Press_MovementKeysThenEnter_ClosesWithTheChosenButton(string key, int expected)
    {
        ButtonDialog dialog = NewDialog("?");

        dialog.Press(new KeyPress(Enum.Parse<KeyKind>(key)));
        dialog.Press(new KeyPress(KeyKind.Enter));

        Assert.AreSequenceEqual([expected], closed);
    }

    [TestMethod]
    public void Press_Escape_ClosesWithNoButton()
    {
        NewDialog("?").Press(new KeyPress(KeyKind.Escape));

        Assert.AreSequenceEqual([-1], closed);
    }

    private ButtonDialog NewDialog(string text) =>
        new(new TuiTheme(useColours: true), TerminalColour.Palette(0), text, ["no", "yes", "don't ask me again"], closed.Add);
}
