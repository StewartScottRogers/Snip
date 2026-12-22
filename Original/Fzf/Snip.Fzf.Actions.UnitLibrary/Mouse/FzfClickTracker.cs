using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Actions.Mouse;

/// <summary>
/// Remembers the mouse button between events and recognises clicks and double clicks, translated from fzf 0.76.0's
/// <c>mouseSequence</c> (<c>src/tui/light.go</c>) and <c>actMouse</c> (<c>src/terminal.go</c>), MIT.
/// </summary>
internal sealed class FzfClickTracker(TimeProvider clock)
{
    /// <summary>Two presses in one cell make a double click when the second is pressed and released within this time (fzf's <c>doubleClickDuration</c>).</summary>
    public static readonly TimeSpan DoubleClickInterval = TimeSpan.FromMilliseconds(500);

    private readonly List<(int Row, int Column)> presses = [];
    private long lastPressTime;
    private FzfMouseButton heldButton;
    private (int Row, int Column) pressedCell;

    /// <summary>Takes the next event in.</summary>
    public FzfPointer Track(FzfMouseEvent mouse)
    {
        bool isButton = IsButton(mouse.Button);
        bool isDoubleClick = isButton && EndsDoubleClick(mouse);
        return isButton && mouse.IsPressed ? Hold(mouse, isDoubleClick) : LetGo(mouse, isDoubleClick);
    }

    private static bool IsButton(FzfMouseButton button) => button is FzfMouseButton.Left or FzfMouseButton.Middle or FzfMouseButton.Right;

    private FzfPointer Hold(FzfMouseEvent mouse, bool isDoubleClick)
    {
        bool isPress = heldButton == FzfMouseButton.None;
        if (isPress)
        {
            pressedCell = (mouse.Row, mouse.Column);
        }

        heldButton = mouse.Button;
        return new FzfPointer(mouse.Row, mouse.Column, IsDown: true, isPress, IsClick: false, isDoubleClick);
    }

    private FzfPointer LetGo(FzfMouseEvent mouse, bool isDoubleClick)
    {
        bool isClick = heldButton != FzfMouseButton.None && pressedCell == (mouse.Row, mouse.Column);
        heldButton = FzfMouseButton.None;
        return new FzfPointer(mouse.Row, mouse.Column, IsDown: false, IsPress: false, isClick, isDoubleClick);
    }

    private bool EndsDoubleClick(FzfMouseEvent mouse)
    {
        bool isRecent = clock.GetElapsedTime(lastPressTime) < DoubleClickInterval;

        // The event does not say whether it is a drag: a press of the button already held is one.
        if (mouse.IsPressed && mouse.Button != heldButton)
        {
            RememberPress(mouse, isRecent);
            return false;
        }

        if (!isRecent || !AreLastPressesInOneCell())
        {
            return false;
        }

        presses.Clear();
        return true;
    }

    private bool AreLastPressesInOneCell() => presses.Count > 1 && presses[^1] == presses[^2];

    private void RememberPress(FzfMouseEvent mouse, bool isRecent)
    {
        lastPressTime = clock.GetTimestamp();
        if (!isRecent || mouse.Button != FzfMouseButton.Left)
        {
            presses.Clear();
        }

        if (mouse.Button == FzfMouseButton.Left)
        {
            presses.Add((mouse.Row, mouse.Column));
        }
    }
}
