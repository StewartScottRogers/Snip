using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.PreviewWindow;
using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Render.Borders;
using Snip.Fzf.Render.Layout;

namespace Snip.Fzf.Actions.Mouse;

/// <summary>
/// Resizing the preview window by dragging the side of its border that faces the list, or the list border's side that
/// faces the preview, translated from <c>actMouse</c> in fzf 0.76.0's <c>src/terminal.go</c> (MIT).
/// </summary>
internal sealed class FzfPreviewBorderDrag(FzfActionContext context)
{
    private HeldBorder held;

    private enum HeldBorder
    {
        None,
        Preview,
        List,
    }

    /// <summary>Lets go of the border.</summary>
    public void Release() => held = HeldBorder.None;

    /// <summary>Takes hold of a border pressed on, and gives the preview the size that puts the held border under the pointer.</summary>
    /// <returns>Whether a border is held.</returns>
    public bool TryDrag(FzfPointer pointer, FzfScreenLayout layout, FzfSection preview)
    {
        FzfPreviewPosition side = SideOfList(layout.ActivePreview.Position);
        if (pointer.IsPress)
        {
            held = PressedBorder(pointer, side, layout.List, preview.Window);
        }

        if (held == HeldBorder.None)
        {
            return false;
        }

        int size = Along(side, preview.Content).Length;
        int newSize = Math.Max(1, SizeAt(pointer, side, preview.Window, size) - ListBorderDistance(layout, side, preview.Window));
        if (newSize != size)
        {
            context.Get<IFzfMousePreview>().Resize(newSize);
        }

        return true;
    }

    // A preview beside the input section is above the list in the reverse layout and below it in the others.
    private FzfPreviewPosition SideOfList(FzfPreviewPosition position)
    {
        if (position != FzfPreviewPosition.Next)
        {
            return position;
        }

        return context.Get<IFzfMouseScreen>().LayoutSettings.Layout == FzfLayout.Reverse ? FzfPreviewPosition.Up : FzfPreviewPosition.Down;
    }

    private static HeldBorder PressedBorder(FzfPointer pointer, FzfPreviewPosition side, FzfSection list, FzfRectangle preview)
    {
        if (pointer.IsIn(preview) && Place(side, pointer) == SideFacing(Along(side, preview), isAtEnd: IsBeforeList(side)))
        {
            return HeldBorder.Preview;
        }

        bool isLevel = IsVertical(side) ? pointer.IsInColumns(preview) : pointer.IsInRows(preview);
        return isLevel && IsOnListSide(pointer, side, list) ? HeldBorder.List : HeldBorder.None;
    }

    private static bool IsOnListSide(FzfPointer pointer, FzfPreviewPosition side, FzfSection list) =>
        HasSideFacingPreview(list.Border, side) && Place(side, pointer) == SideFacing(Along(side, list.Window), isAtEnd: !IsBeforeList(side));

    private static int SideFacing(Span span, bool isAtEnd) => isAtEnd ? span.End - 1 : span.Start;

    private static int SizeAt(FzfPointer pointer, FzfPreviewPosition side, FzfRectangle preview, int size)
    {
        Span span = Along(side, preview);
        int moved = Place(side, pointer) - span.Start;
        return IsBeforeList(side) ? moved - (span.Length - size) + 1 : size - moved;
    }

    // How far the list's border is from the preview's: next to it, or beyond the header lines a "next" preview has between.
    private int ListBorderDistance(FzfScreenLayout layout, FzfPreviewPosition side, FzfRectangle preview)
    {
        if (held != HeldBorder.List)
        {
            return 0;
        }

        if (layout.ActivePreview.Position != FzfPreviewPosition.Next)
        {
            return 1;
        }

        Span previewSpan = Along(side, preview);
        Span listSpan = Along(side, layout.List.Window);
        return 1 + (IsBeforeList(side) ? listSpan.Start - previewSpan.End : previewSpan.Start - listSpan.End);
    }

    private static bool HasSideFacingPreview(FzfBorderStyle listBorder, FzfPreviewPosition side) => side switch
    {
        FzfPreviewPosition.Up => listBorder.HasTop(),
        FzfPreviewPosition.Down => listBorder.HasBottom(),
        FzfPreviewPosition.Left => listBorder.HasLeft(),
        _ => listBorder.HasRight(),
    };

    private static bool IsVertical(FzfPreviewPosition side) => side is FzfPreviewPosition.Up or FzfPreviewPosition.Down;

    private static bool IsBeforeList(FzfPreviewPosition side) => side is FzfPreviewPosition.Up or FzfPreviewPosition.Left;

    private static int Place(FzfPreviewPosition side, FzfPointer pointer) => IsVertical(side) ? pointer.Row : pointer.Column;

    private static Span Along(FzfPreviewPosition side, FzfRectangle rectangle) =>
        IsVertical(side) ? new Span(rectangle.Top, rectangle.Height) : new Span(rectangle.Left, rectangle.Width);

    // The rows or the columns of a rectangle, whichever the border moves along.
    private readonly record struct Span(int Start, int Length)
    {
        public int End => Start + Length;
    }
}
