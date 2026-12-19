using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.PreviewWindow;
using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Render.Borders;

namespace Snip.Fzf.Render.Layout;

/// <summary>The preview window: <c>resizeWindows</c>'s <c>computePreviewSize</c> and <c>resizePreviewWindows</c>.</summary>
internal sealed partial class FzfScreenLayoutBuilder
{
    /// <summary>fzf's <c>calculateSize</c>: a size or share of <paramref name="whole"/>, at least <paramref name="minimum"/>, leaving <paramref name="occupied"/>.</summary>
    internal static int CalculateSize(int whole, FzfSize size, int occupied, int minimum)
    {
        int maximum = Math.Max(whole - occupied, minimum);
        int wanted = size.IsPercent ? (int)(whole * 0.01 * size.Value) : (int)size.Value + minimum - 1;
        return Constrain(wanted, minimum, maximum);
    }

    /// <summary>fzf's <c>computePreviewSize</c>: the preview's height or width, and the least it can be.</summary>
    private (int Size, int Minimum) PreviewSize(FzfPreviewWindowSpec spec)
    {
        (int minimumWidth, int minimumHeight) = rules.MinimumPreviewSize(spec);
        if (FzfLayoutRules.IsVertical(spec.Position))
        {
            int minimumWindowHeight = FzfLayoutRules.MinimumHeight - (settings.Inputless ? 1 : 0) - (rules.NoSeparatorLine ? 1 : 0);
            return (CalculateSize(height, spec.Size, minimumWindowHeight, minimumHeight), minimumHeight);
        }

        int minimumListWidth = FzfLayoutRules.MinimumWidth + (shapes.List.HasLeft() ? 2 : 0) + (shapes.List.HasRight() ? 1 : 0);
        return (CalculateSize(width, spec.Size, minimumListWidth, minimumWidth), minimumWidth);
    }

    /// <summary>fzf's <c>resizePreviewWindows</c>: places <paramref name="spec"/>, or its alternative below its threshold.</summary>
    private void ResizePreview(FzfPreviewWindowSpec spec)
    {
        activePreview = spec;
        if (spec.Size.Value == 0)
        {
            return;
        }

        int size = PreviewSize(spec).Size;
        if (HasThreshold(spec) && size < spec.Threshold)
        {
            activePreview = spec.Alternative!;
            if (!activePreview.Hidden)
            {
                ResizePreview(activePreview);
            }

            return;
        }

        if (!spec.Hidden)
        {
            PlacePreview(spec, size);
        }
    }

    private void PlacePreview(FzfPreviewWindowSpec spec, int size)
    {
        switch (spec.Position)
        {
            case FzfPreviewPosition.Left:
                PlacePreviewLeft(spec, size);
                break;
            case FzfPreviewPosition.Right:
                PlacePreviewRight(spec, size);
                break;
            default:
                PlacePreviewVertically(spec, size);
                break;
        }
    }

    /// <summary>fzf's <c>computeVerticalSize</c> and the <c>up</c>, <c>down</c> and <c>next</c> cases.</summary>
    private void PlacePreviewVertically(FzfPreviewWindowSpec spec, int size)
    {
        listStickToRight = listStickToRight && !rules.PreviewBorder(spec).HasRight();
        WidenWhenStickingToRight();
        int previewHeight = Constrain(size, PreviewSize(spec).Minimum, availableLines);
        previewNextSize = spec.Position == FzfPreviewPosition.Next ? previewHeight : 0;
        int listDown = IsAboveList(spec.Position) ? previewHeight : 0;
        PlaceListBorder(top + listDown, left, width, height - previewHeight);
        PlaceList(listDown, 0, 0, previewHeight);
        PlacePreviewWindow(spec, VerticalPreviewTop(spec.Position, previewHeight), left, width, previewHeight);
    }

    /// <summary>Whether the preview sits above the list: <c>up</c>, or <c>next</c> in the reverse layout.</summary>
    private bool IsAboveList(FzfPreviewPosition position) =>
        position == FzfPreviewPosition.Up || (position == FzfPreviewPosition.Next && settings.Layout == FzfLayout.Reverse);

    private int VerticalPreviewTop(FzfPreviewPosition position, int previewHeight) => position switch
    {
        FzfPreviewPosition.Up => top,
        FzfPreviewPosition.Down => top + height - previewHeight,
        _ when settings.Layout == FzfLayout.Reverse => InputBorderTop() + inputBorderHeight,
        _ => InputBorderTop() - previewHeight,
    };

    private void PlacePreviewLeft(FzfPreviewWindowSpec spec, int previewWidth)
    {
        if (shapes.Border.HasRight() && !HasListBorder)
        {
            innerWidth++;
        }

        int gap = HasListBorder ? 0 : 1;
        PlaceList(0, previewWidth + gap, previewWidth + gap, 0);
        PlaceListBorder(top, left + previewWidth, width - previewWidth, height);
        PlacePreviewWindow(spec, top, left, previewWidth, height);
    }

    private void PlacePreviewRight(FzfPreviewWindowSpec spec, int previewWidth)
    {
        listStickToRight = shapes.Border.HasRight() && !rules.PreviewBorder(spec).HasRight();
        WidenWhenStickingToRight();
        PlaceListBorder(top, left, width - previewWidth, height);
        PlaceList(0, 0, previewWidth, 0);
        PlacePreviewWindow(spec, top, left + width - previewWidth, previewWidth, height);
    }

    /// <summary>fzf's <c>createPreviewWindow</c>: the border window, and inside it the text window, a column short for the scrollbar when the border has no right side.</summary>
    private void PlacePreviewWindow(FzfPreviewWindowSpec spec, int windowTop, int windowLeft, int windowWidth, int windowHeight)
    {
        FzfBorderStyle shape = rules.PreviewBorder(spec);
        int contentWidth = windowWidth - FzfLayoutRules.Columns(shape) - (settings.HasScrollbar && !shape.HasRight() ? 1 : 0);
        preview = new FzfSection(
            Window(windowTop, windowLeft, windowWidth, windowHeight),
            Window(
                windowTop + (shape.HasTop() ? 1 : 0),
                windowLeft + (shape.HasLeft() ? FzfLayoutRules.SideColumns : 0),
                contentWidth,
                windowHeight - FzfLayoutRules.Lines(shape)),
            shape);
    }
}
