using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Render.Borders;
using Snip.Fzf.Render.Layout;

namespace Snip.Fzf.Actions.Mouse;

/// <summary>
/// Dragging in the preview window, translated from <c>actMouse</c> in fzf 0.76.0's <c>src/terminal.go</c> (MIT): its text
/// scrolls with the pointer, its scroll bar moves to it, and its border resizes the window (<see cref="FzfPreviewBorderDrag"/>).
/// </summary>
internal sealed class FzfPreviewDrag(FzfActionContext context)
{
    private readonly FzfPreviewBorderDrag border = new(context);
    private int? textRow;
    private bool holdsThumb;

    /// <summary>Lets go of whatever is dragged.</summary>
    public void Release()
    {
        textRow = null;
        holdsThumb = false;
        border.Release();
    }

    /// <summary>Handles a held button that pressed on the preview or its border, or drags from there.</summary>
    /// <returns>Whether the event was the preview's.</returns>
    public bool TryDrag(FzfPointer pointer, FzfScreenLayout layout, FzfSection preview) =>
        TryDragText(pointer, preview.Content)
        || TryDragThumb(pointer, preview.Content, (int)layout.ActivePreview.HeaderLines)
        || border.TryDrag(pointer, layout, preview);

    private bool TryDragText(FzfPointer pointer, FzfRectangle content)
    {
        if (textRow is null && !(pointer.IsPress && pointer.IsIn(content)))
        {
            return false;
        }

        // fzf does not scroll for a drag that leaves the screen's top row.
        if (textRow > 0)
        {
            context.Get<IFzfMousePreview>().ScrollBy(textRow.Value - pointer.Row);
        }

        textRow = pointer.Row;
        return true;
    }

    private bool TryDragThumb(FzfPointer pointer, FzfRectangle content, int headerLines)
    {
        FzfRectangle bar = new(content.Top + headerLines, content.Left + content.Width, 1, content.Height - headerLines);
        holdsThumb = holdsThumb || (pointer.IsPress && pointer.IsIn(bar));
        if (holdsThumb)
        {
            MoveThumb(pointer.Row - bar.Top, bar.Height, headerLines);
        }

        return holdsThumb;
    }

    private void MoveThumb(int line, int height, int headerLines)
    {
        IFzfMousePreview preview = context.Get<IFzfMousePreview>();
        int lines = preview.LineCount - headerLines;
        int hidden = lines - height;
        FzfScrollbarThumb thumb = FzfScrollbarThumb.For(1, lines, height, Math.Min(hidden, preview.Offset - headerLines));
        if (thumb.Length > 0)
        {
            int offset = headerLines + FzfScrollbarThumb.OffsetAt(thumb.StartCentredOn(line, height), hidden, height - thumb.Length);
            preview.ScrollTo(offset, offset >= hidden);
        }
    }
}
