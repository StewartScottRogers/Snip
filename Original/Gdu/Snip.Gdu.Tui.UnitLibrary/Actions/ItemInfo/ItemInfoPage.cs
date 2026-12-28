using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Screen;
using Snip.Gdu.Tui.Widgets;

namespace Snip.Gdu.Tui.Actions.ItemInfo;

/// <summary>
/// gdu's "Item info" box. As in gdu, the listing keeps some keys while it is shown: the arrows and j/k select another
/// item, which the box then shows, and any other key has the box read the selected item again before it acts, so
/// after h or l the box still shows the item of before. i, q and Escape close it; ?, Enter and the other movement
/// keys do nothing.
/// </summary>
internal sealed class ItemInfoPage : IPage
{
    private const int BoxWidth = 80;

    // Rows of the box that are not text: its border and two rows of space, above and below.
    private const int FrameRows = 6;

    private readonly TuiSession session;
    private ItemInfoText shown;

    /// <summary>Initializes a new instance of the <see cref="ItemInfoPage"/> class.</summary>
    /// <param name="session">The UI.</param>
    /// <param name="item">The item it is about at first.</param>
    public ItemInfoPage(TuiSession session, DiskItem item)
    {
        this.session = session;
        shown = ItemInfoText.Of(session, item);
    }

    /// <inheritdoc/>
    public void Draw(ScreenBuffer screen)
    {
        // A box taller than the screen loses its top and bottom alike.
        ScreenArea area = new((screen.Rows - shown.BoxRows) / 2, (screen.Columns - BoxWidth) / 2, shown.BoxRows, BoxWidth);
        BoxFrame.Draw(screen, area, session.Theme.Box, session.Theme.Box, hasFocus: false);
        BoxFrame.DrawTitle(screen, area, " Item info ", session.Theme.BoxTitle);
        ScreenArea inside = area.Inside(3);
        int row = inside.Row;
        foreach (StyledText line in shown.Lines.SelectMany(line => line.Wrap(inside.Columns)).Take(shown.BoxRows - FrameRows))
        {
            screen.Put(row++, inside.Column, line, inside.Columns);
        }
    }

    /// <inheritdoc/>
    public bool Press(KeyPress key)
    {
        if (key.Kind == KeyKind.Interrupt || key.Character == 'Q')
        {
            return false;
        }

        if (IsClosing(key))
        {
            session.ClosePage(this);
            return true;
        }

        return key.Character == '?' || PressWhileShown(key);
    }

    private static bool IsClosing(KeyPress key) => key.Kind == KeyKind.Escape || key.Character is 'i' or 'q';

    private bool PressWhileShown(KeyPress key)
    {
        // The disk screen has no item to show, and keeps its keys.
        if (session.Browser.Current is null)
        {
            return false;
        }

        Movement movement = MovementKeys.Of(key);
        if (movement is Movement.Up or Movement.Down)
        {
            session.Browser.Move(movement);
        }

        ReadSelectedRow();
        return movement != Movement.None || key.Kind == KeyKind.Enter;
    }

    // In an empty directory the box stays as it is.
    private void ReadSelectedRow()
    {
        if (ItemInfoAction.ItemOfSelectedRow(session.Browser) is { } item)
        {
            shown = ItemInfoText.Of(session, item);
        }
    }
}
