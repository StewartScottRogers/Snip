using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Movement;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Render.Borders;
using Snip.Fzf.Render.Layout;
using Snip.Fzf.Session.Selection;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Actions.Mouse;

/// <summary>
/// The mouse in the list window, with the prompt and header lines drawn inside it, translated from <c>actMouse</c> in
/// fzf 0.76.0's <c>src/terminal.go</c> (MIT). Lines count from the prompt's end of the window.
/// </summary>
internal sealed class FzfListPointer(FzfActionContext context)
{
    private static readonly FzfBindingTrigger DoubleClick = FzfBindingTrigger.Key("double-click");

    private bool holdsThumb;

    private IFzfMouseScreen Screen => context.Get<IFzfMouseScreen>();

    /// <summary>Lets go of the scroll bar.</summary>
    public void Release() => holdsThumb = false;

    /// <summary>Moves the cursor, the query's cursor or the scroll bar to the pointer.</summary>
    /// <returns>The trigger whose actions run next, or <see langword="null"/> for none.</returns>
    public FzfBindingTrigger? Handle(FzfPointer pointer, FzfMouseEvent mouse)
    {
        FzfScreenLayout layout = Screen.Layout;
        FzfRectangle window = layout.List.Content;
        if (!holdsThumb && !pointer.IsIn(window))
        {
            return null;
        }

        int firstItemLine = layout.InputLinesInList + layout.HeaderLinesInList;
        int column = pointer.Column - window.Left;
        int line = LineAt(pointer.Row - window.Top, window.Height, firstItemLine);
        return line < firstItemLine && !holdsThumb
            ? HandlePromptOrHeader(pointer, layout, line, column)
            : HandleThumbOrItem(pointer, mouse, line - firstItemLine, isLastColumn: column == window.Width - 1);
    }

    private int LineAt(int row, int height, int firstItemLine) => Screen.LayoutSettings.Layout switch
    {
        FzfLayout.Reverse => row,
        FzfLayout.ReverseList when row < height - firstItemLine => row + firstItemLine,
        _ => height - row - 1,
    };

    private void DragThumb(int line)
    {
        FzfSelection selection = context.Get<FzfSelection>();
        IFzfListViewport viewport = context.Get<IFzfListViewport>();
        int linesEach = Screen.AverageItemLines;
        int total = selection.Results.Count;
        int height = viewport.MaxItems;
        FzfScrollbarThumb thumb = FzfScrollbarThumb.For(linesEach, total, height, viewport.Offset);
        int start = thumb.StartCentredOn(line, height);
        if (thumb.Length > 0 && start != thumb.Start)
        {
            int previousOffset = viewport.Offset;
            viewport.Offset = FzfScrollbarThumb.OffsetAt(start, (total * linesEach) - height, (height * linesEach) - thumb.Length);
            selection.SetCursor(selection.Cursor + viewport.Offset - previousOffset);
        }
    }

    private FzfBindingTrigger? HandleThumbOrItem(FzfPointer pointer, FzfMouseEvent mouse, int listLine, bool isLastColumn)
    {
        holdsThumb = holdsThumb || (pointer.IsPress && isLastColumn);
        if (holdsThumb)
        {
            DragThumb(listLine);
            return null;
        }

        return Screen.ItemPositionAt(listLine) is int position
            ? HandleItem(pointer, mouse, position, canDoubleClick: !isLastColumn)
            : null;
    }

    private FzfBindingTrigger? HandleItem(FzfPointer pointer, FzfMouseEvent mouse, int position, bool canDoubleClick)
    {
        FzfSelection selection = context.Get<FzfSelection>();
        if (canDoubleClick && pointer.IsDoubleClick && selection.SetCursor(position))
        {
            return DoubleClick;
        }

        if (!pointer.IsDown)
        {
            return null;
        }

        selection.SetCursor(position);
        return FzfMouseTriggers.OfPress(mouse);
    }

    private FzfBindingTrigger? HandlePromptOrHeader(FzfPointer pointer, FzfScreenLayout layout, int line, int column)
    {
        if (pointer.IsDown && line == 0 && layout.InputLinesInList > 0)
        {
            FzfQueryPointer.MoveCursor(context, column);
        }

        return pointer.IsClick && layout.Header is null ? HandleHeader(layout, line, column) : null;
    }

    private FzfBindingTrigger? HandleHeader(FzfScreenLayout layout, int line, int column)
    {
        FzfLayoutSettings settings = Screen.LayoutSettings;

        // Past the input's lines: --header-first always gives the header a window of its own, so it is never here.
        int headerLine = line - layout.InputLinesInList;
        int headerColumn = column - Screen.SignColumns;
        if (headerLine < 0 || headerColumn < 0)
        {
            return null;
        }

        int lineFromTop = settings.Layout == FzfLayout.Reverse ? headerLine + 1 : layout.HeaderLinesInList - headerLine;
        context.Get<FzfSectionClicks>().ClickHeader(lineFromTop, headerColumn + 1);
        return FzfTriggerEvents.ClickHeader;
    }
}
