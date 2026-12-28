using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Actions.Filtering;
using Snip.Gdu.Tui.Input;

namespace Snip.Gdu.Tui;

/// <summary>
/// What the mouse does with <c>--mouse</c>, as gdu 6.0.0's <c>onMouse</c> and tview's widgets: it acts on the listing alone,
/// never on a dialog, the help or another page shown over it, so that no click answers a question.
/// A click selects a row, a double click opens the selected item wherever it is, and the wheel moves the selection by one.
/// </summary>
/// <param name="session">The UI.</param>
internal sealed class TuiMouse(TuiSession session)
{
    private readonly MouseTracker tracker = new(session.Machine.Clock);

    /// <summary>Acts on a report of the mouse.</summary>
    /// <param name="report">The report.</param>
    public void Receive(MouseReport report)
    {
        if (!session.Options.UseMouse)
        {
            return;
        }

        (int columns, int rows) = session.ScreenSize;
        (IReadOnlyList<MouseAction> actions, int column, int row) = tracker.Take(report, columns, rows);
        foreach (MouseAction action in actions)
        {
            // An action may open a page, which then has the mouse to itself.
            if (!session.IsCoveredByAPage)
            {
                Act(action, column, row);
            }
        }
    }

    private void Act(MouseAction action, int column, int row)
    {
        switch (action)
        {
            case MouseAction.LeftDown:
                Focus(column, row);
                break;
            case MouseAction.LeftClick:
                Select(row);
                break;
            case MouseAction.LeftDoubleClick:
                Open();
                break;
            default:
                Move(action == MouseAction.WheelUp ? Movement.Up : Movement.Down);
                break;
        }
    }

    // The widget clicked takes the keys: the table, a filter's line, or a bar, which does nothing with them.
    private void Focus(int column, int row)
    {
        (int firstRow, int height) = session.TableRows;
        bool isInTable = row >= firstRow && row < firstRow + height;
        FilterInputLines? lines = session.FilterLines;
        if (lines is not null && row == session.ScreenSize.Rows - 1 && lines.TakeClick(column, session.ScreenSize.Columns))
        {
            session.TableHasFocus = true;
            return;
        }

        session.TableHasFocus = isInTable;
        lines?.LoseKeys();
    }

    private void Select(int row)
    {
        (int firstRow, int height) = session.TableRows;
        if (row < firstRow || row >= firstRow + height)
        {
            return;
        }

        if (session.Disks is { IsShown: true } disks)
        {
            disks.Disks.SelectRow(disks.Disks.FirstVisibleRow + row - firstRow);
        }
        else
        {
            session.Browser.SelectRow(session.Browser.FirstVisibleRow + row - firstRow);
        }
    }

    private void Move(Movement movement)
    {
        if (session.Disks is { IsShown: true } disks)
        {
            disks.Disks.Move(movement);
        }
        else
        {
            session.Browser.Move(movement);
        }
    }

    private void Open()
    {
        if (session.Disks is { IsShown: true } disks)
        {
            disks.Press(new KeyPress(KeyKind.Enter));
        }
        else if (!session.Browser.IsAtTop && session.Browser.SelectedRow == 0)
        {
            session.Browser.OpenParent();
        }
        else
        {
            OpenItem();
        }
    }

    // The /.. row of the top and an empty directory have no item.
    private void OpenItem()
    {
        if (session.Browser.SelectedItem is DiskDirectory)
        {
            session.Browser.OpenSelected();
        }
        else if (session.Browser.SelectedItem is not null)
        {
            View();
        }
    }

    // gdu says that viewing is off before it looks for an archive, unlike its v key.
    private void View()
    {
        if (session.Options.ViewingIsDisabled)
        {
            session.ShowMessage(" Viewing files is disabled!");
        }
        else
        {
            session.RunAction('v');
        }
    }
}
