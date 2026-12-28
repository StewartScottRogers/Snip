namespace Snip.Gdu.Tui.Input;

/// <summary>
/// Makes clicks, double clicks and turns of the wheel out of mouse reports, as tcell v2.13.10 reads a report and tview v0.42.0
/// compares it with the one before. A click is a button let go on the cell it was pressed on; it is a double one when any
/// button's click was no more than half a second before.
/// </summary>
/// <param name="clock">The clock of the double click.</param>
internal sealed class MouseTracker(TimeProvider clock)
{
    private static readonly TimeSpan DoubleClickInterval = TimeSpan.FromMilliseconds(500);

    // By the bits of the code that name a button; 3 names none.
    private static readonly Dictionary<int, Button> Buttons = new()
    {
        [0] = Button.Left,
        [1] = Button.Middle,
        [2] = Button.Right,
        [0x40] = Button.WheelUp,
        [0x41] = Button.WheelDown,
        [0x42] = Button.OtherWheel,
        [0x43] = Button.OtherWheel,
    };

    private bool isPressed;
    private Button held;
    private (int Column, int Row) pressedAt;
    private long? clicked;

    private enum Button
    {
        None,
        Left,
        Middle,
        Right,
        WheelUp,
        WheelDown,
        OtherWheel,
    }

    /// <summary>Takes the next report.</summary>
    /// <param name="report">The report.</param>
    /// <param name="columns">The screen's width; the report's cell is moved into the screen.</param>
    /// <param name="rows">The screen's height.</param>
    /// <returns>What the mouse did, in tview's order, and where.</returns>
    public (IReadOnlyList<MouseAction> Actions, int Column, int Row) Take(MouseReport report, int columns, int rows)
    {
        (int Column, int Row) at = (Math.Clamp(report.Column, 0, Math.Max(0, columns - 1)), Math.Clamp(report.Row, 0, Math.Max(0, rows - 1)));
        Button now = ButtonOf(report);
        List<MouseAction> actions = [];
        if (now != held)
        {
            Release(actions, at);
            Press(actions, now, at);
        }

        if (now is Button.WheelUp or Button.WheelDown)
        {
            actions.Add(now == Button.WheelUp ? MouseAction.WheelUp : MouseAction.WheelDown);
        }

        held = now;
        return (actions, at.Column, at.Row);
    }

    // The button that was held goes up.
    private void Release(List<MouseAction> actions, (int Column, int Row) at)
    {
        if (!IsPushed(held) || at != pressedAt)
        {
            return;
        }

        bool isDouble = CountClick();
        if (held == Button.Left)
        {
            actions.Add(isDouble ? MouseAction.LeftDoubleClick : MouseAction.LeftClick);
        }
    }

    // Whether the click makes a double one with the click before; a double one is not the first of another.
    private bool CountClick()
    {
        bool isDouble = clicked is long last && clock.GetElapsedTime(last) <= DoubleClickInterval;
        clicked = isDouble ? null : clock.GetTimestamp();
        return isDouble;
    }

    private void Press(List<MouseAction> actions, Button now, (int Column, int Row) at)
    {
        if (!IsPushed(now))
        {
            return;
        }

        pressedAt = at;
        if (now == Button.Left)
        {
            actions.Add(MouseAction.LeftDown);
        }
    }

    // A button one presses and lets go, not the wheel.
    private static bool IsPushed(Button button) => button is Button.Left or Button.Middle or Button.Right;

    // A release, and a move with nothing pressed before it, hold no button.
    private Button ButtonOf(MouseReport report)
    {
        bool isMotion = (report.Code & 0x20) != 0;
        if (report.IsRelease)
        {
            isPressed = false;
            return Button.None;
        }

        if (isMotion && !isPressed)
        {
            return Button.None;
        }

        bool isWheel = (report.Code & 0x42) == 0x40;
        isPressed |= !isMotion && !isWheel;
        return Buttons.GetValueOrDefault(report.Code & 0x43);
    }
}
