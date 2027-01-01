using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.Info;
using Snip.Fzf.Options.Typed.PreviewWindow;
using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Render.Borders;

namespace Snip.Fzf.Render.Layout;

/// <summary>
/// The questions fzf 0.76.0's <c>Terminal</c> asks before and while it lays out its screen: which sections have
/// windows of their own, whether the separator line is shown, and how much room the preview needs.
/// </summary>
/// <param name="settings">The layout settings.</param>
/// <param name="shapes">The section border styles resolved from <paramref name="settings"/>.</param>
internal sealed class FzfLayoutRules(FzfLayoutSettings settings, FzfSectionShapes shapes)
{
    /// <summary>fzf's <c>minWidth</c>: the fewest columns the list keeps.</summary>
    public const int MinimumWidth = 4;

    /// <summary>fzf's <c>minHeight</c>: the fewest lines the list and input keep.</summary>
    public const int MinimumHeight = 3;

    /// <summary>The columns a left or right border side takes, fzf's <c>1 + borderWidth</c>.</summary>
    public static int SideColumns => FzfBorderEdges.SideColumns;

    /// <summary>The settings.</summary>
    public FzfLayoutSettings Settings => settings;

    /// <summary>The resolved border styles.</summary>
    public FzfSectionShapes Shapes => shapes;

    /// <summary>The layout.</summary>
    public FzfLayout Layout => settings.Layout;

    /// <summary>fzf's <c>visibleHeaderLines</c>: the header text and header lines shown, none while the header is hidden.</summary>
    public int VisibleHeaderLines => settings.HeaderVisible ? settings.HeaderTextLines + settings.HeaderLines : 0;

    /// <summary>fzf's <c>noSeparatorLine</c>: whether the input takes one line rather than two.</summary>
    public bool NoSeparatorLine => settings.Inputless || NoSeparatorLineFor(settings.Info, HasSeparator);

    /// <summary>Whether the separator is drawn (<c>separatorLength</c> more than zero): one is given, or fzf's default is not made redundant by a border.</summary>
    public bool HasSeparator => SeparatorLength > 0;

    /// <summary>fzf's <c>needPreviewWindow</c> for the first frame: a preview command and a visible preview layout.</summary>
    public bool NeedPreviewWindow => settings.HasPreviewCommand && IsVisible(settings.Preview);

    /// <summary>The lines a border style's top and bottom take, fzf's <c>borderLines</c>.</summary>
    public static int Lines(FzfBorderStyle style) => (style.HasTop() ? 1 : 0) + (style.HasBottom() ? 1 : 0);

    /// <summary>The columns a border style's left and right take, fzf's <c>borderColumns</c>.</summary>
    public static int Columns(FzfBorderStyle style) => (style.HasLeft() ? SideColumns : 0) + (style.HasRight() ? SideColumns : 0);

    /// <summary>fzf's <c>noSeparatorLine(style, separator)</c>: inline counters share the prompt line; hidden and inline-right ones too without a separator.</summary>
    public static bool NoSeparatorLineFor(FzfInfoPlacement info, bool separator) => info switch
    {
        FzfInfoPlacement.Inline => true,
        FzfInfoPlacement.Hidden or FzfInfoPlacement.InlineRight => !separator,
        _ => false,
    };

    /// <summary>fzf's <c>previewOpts.Visible</c>: a size, or an alternative with a size.</summary>
    public static bool IsVisible(FzfPreviewWindowSpec preview) => preview.Size.Value > 0 || preview.Alternative is { Size.Value: > 0 };

    /// <summary>Whether a preview position stacks the preview above or below the list rather than beside it.</summary>
    public static bool IsVertical(FzfPreviewPosition position) => position is FzfPreviewPosition.Up or FzfPreviewPosition.Down or FzfPreviewPosition.Next;

    /// <summary>fzf's <c>resolveInputBorderShape</c> and <c>inputBorderFacesList</c>: whether the input's border draws a line toward the list.</summary>
    public static bool InputBorderFacesList(FzfLayout layout, FzfBorderStyle input)
    {
        bool reverse = layout == FzfLayout.Reverse;
        if (input == FzfBorderStyle.Line)
        {
            return true;
        }

        return reverse ? input.HasBottom() : input.HasTop();
    }

    /// <summary>fzf's <c>previewOpts.Border</c>: <c>border-line</c> becomes the side facing the list.</summary>
    public static FzfBorderStyle PreviewBorder(FzfPreviewWindowSpec preview, FzfLayout layout) => preview.Border != FzfBorderStyle.Line
        ? preview.Border
        : preview.Position switch
        {
            FzfPreviewPosition.Up => FzfBorderStyle.Bottom,
            FzfPreviewPosition.Down => FzfBorderStyle.Top,
            FzfPreviewPosition.Left => FzfBorderStyle.Right,
            FzfPreviewPosition.Right => FzfBorderStyle.Left,
            _ => layout == FzfLayout.Reverse ? FzfBorderStyle.Bottom : FzfBorderStyle.Top,
        };

    /// <summary>The preview's border style in this layout.</summary>
    public FzfBorderStyle PreviewBorder(FzfPreviewWindowSpec preview) => PreviewBorder(preview, Layout);

    /// <summary>fzf's <c>minPreviewSize</c>: one column and line inside the border, and a column for the scrollbar beside the list when the border has no right side.</summary>
    public (int Width, int Height) MinimumPreviewSize(FzfPreviewWindowSpec preview)
    {
        FzfBorderStyle border = PreviewBorder(preview);
        int width = 1 + Columns(border);
        bool needsScrollbarColumn = !IsVertical(preview.Position) && settings.HasScrollbar && !border.HasRight();
        return (needsScrollbarColumn ? width + 1 : width, 1 + Lines(border));
    }

    /// <summary>The fewest columns and lines <c>adjustMarginAndPadding</c> keeps for the finder inside margin and padding.</summary>
    public (int Width, int Height) MinimumArea()
    {
        int width = MinimumWidth;
        int height = MinimumHeight - (settings.Inputless ? 1 : 0) - (NoSeparatorLine ? 1 : 0);
        if (!NeedPreviewWindow)
        {
            return (width, height);
        }

        (int previewWidth, int previewHeight) = MinimumPreviewSize(settings.Preview);
        return IsVertical(settings.Preview.Position)
            ? (Math.Max(previewWidth, width), height + previewHeight)
            : (width + previewWidth, Math.Max(previewHeight, height));
    }

    /// <summary>fzf's <c>hasHeaderWindow</c>: whether the header text has a window of its own.</summary>
    public bool HasHeaderWindow()
    {
        if (!settings.HeaderVisible)
        {
            return false;
        }

        if (HeaderLinesWindow().HasWindow)
        {
            return settings.HeaderTextLines > 0;
        }

        if (shapes.Header != FzfBorderStyle.None || settings.HeaderFirst)
        {
            return settings.HeaderTextLines + settings.HeaderLines > 0;
        }

        return shapes.Input != FzfBorderStyle.None;
    }

    /// <summary>fzf's <c>determineHeaderLinesShape</c>: whether the header lines have a window of their own, and its border.</summary>
    public (bool HasWindow, FzfBorderStyle Shape) HeaderLinesWindow()
    {
        if (!settings.HeaderVisible || settings.HeaderLines == 0)
        {
            return (false, FzfBorderStyle.None);
        }

        if (shapes.HeaderLines != FzfBorderStyle.Undefined)
        {
            return (true, shapes.HeaderLines);
        }

        return HeaderLinesWindowFromHeader();
    }

    /// <summary>The second half of <c>determineHeaderLinesShape</c>, without <c>--header-lines-border</c>: the header's style or none.</summary>
    private (bool HasWindow, FzfBorderStyle Shape) HeaderLinesWindowFromHeader()
    {
        bool noHeaderText = settings.HeaderTextLines == 0;
        FzfBorderStyle shape = noHeaderText ? shapes.Header : FzfBorderStyle.None;
        if (Layout == FzfLayout.ReverseList)
        {
            return (true, shape);
        }

        return noHeaderText ? HeaderLinesWindowWithoutHeaderText() : (settings.HeaderFirst, shape);
    }

    /// <summary>Without header text, the header lines get a window of their own only first and without a header border; otherwise they take the header's window.</summary>
    private (bool HasWindow, FzfBorderStyle Shape) HeaderLinesWindowWithoutHeaderText()
    {
        bool phantomFirst = settings.HeaderFirst && shapes.Header == FzfBorderStyle.None;
        return (phantomFirst, shapes.Header);
    }

    /// <summary>fzf's <c>separatorLength</c>: the default separator's width is zero where a border separates the input from the list.</summary>
    private int SeparatorLength => settings.Separator is { } separator
        ? FzfDisplayWidth.Of(separator.Split('\n', 2)[0])
        : SeparatedByBorder() ? 0 : 1;

    /// <summary>fzf's <c>separatedByBorder</c>.</summary>
    private bool SeparatedByBorder()
    {
        if (InputBorderFacesList(Layout, shapes.Input))
        {
            return true;
        }

        if (settings.HasPreviewCommand && Chain(settings.Preview).Any(preview => preview.Position == FzfPreviewPosition.Next))
        {
            return Chain(settings.Preview).All(SeparatesAsNext);
        }

        return SeparatedFromFacingSection();
    }

    private bool SeparatesAsNext(FzfPreviewWindowSpec preview) =>
        preview.Position == FzfPreviewPosition.Next && !preview.Hidden && preview.Size.Value > 0 && BorderFacesInput(PreviewBorder(preview));

    private bool SeparatedFromFacingSection()
    {
        (bool hasHeaderLinesWindow, FzfBorderStyle headerLinesShape) = HeaderLinesWindow();
        bool hasHeaderWindow = HasHeaderWindow();
        return HasInputWindow(settings.Preview.Position, hasHeaderWindow, hasHeaderLinesWindow)
            && BorderFacesInput(SectionFacingInput(hasHeaderWindow, hasHeaderLinesWindow, headerLinesShape));
    }

    /// <summary>The border of the section next to the input on the list's side: the header's, the header lines', or the list's.</summary>
    private FzfBorderStyle SectionFacingInput(bool hasHeaderWindow, bool hasHeaderLinesWindow, FzfBorderStyle headerLinesShape)
    {
        if (HeaderFacesInput(hasHeaderWindow))
        {
            return shapes.Header;
        }

        return HeaderLinesFaceInput(hasHeaderWindow, hasHeaderLinesWindow) ? headerLinesShape : shapes.List;
    }

    /// <summary>A header with lines in a window of its own sits between the list and the input, unless it goes first or inline.</summary>
    private bool HeaderFacesInput(bool hasHeaderWindow) =>
        hasHeaderWindow && VisibleHeaderLines > 0 && !settings.HeaderFirst && shapes.Header != FzfBorderStyle.Inline;

    /// <summary>Header lines in a window of their own sit next to the input, except past the list in reverse-list or moved past the input by <c>--header-first</c>.</summary>
    private bool HeaderLinesFaceInput(bool hasHeaderWindow, bool hasHeaderLinesWindow) =>
        hasHeaderLinesWindow && Layout != FzfLayout.ReverseList && (hasHeaderWindow || !settings.HeaderFirst);

    /// <summary>
    /// Whether the input gets a window of its own (<c>resizeWindows</c>'s <c>hasInputWindow</c>, without
    /// <c>--no-input</c>): with its own border, a header or header lines window, or a preview at <c>next</c>.
    /// </summary>
    public bool HasInputWindow(FzfPreviewPosition previewPosition, bool hasHeaderWindow, bool hasHeaderLinesWindow) =>
        previewPosition == FzfPreviewPosition.Next || shapes.Input != FzfBorderStyle.None || hasHeaderWindow || hasHeaderLinesWindow;

    /// <summary>fzf's <c>borderFacingInput</c>.</summary>
    private bool BorderFacesInput(FzfBorderStyle shape) =>
        shape == FzfBorderStyle.Inline || (Layout == FzfLayout.Reverse ? shape.HasTop() : shape.HasBottom());

    private static IEnumerable<FzfPreviewWindowSpec> Chain(FzfPreviewWindowSpec preview)
    {
        for (FzfPreviewWindowSpec? current = preview; current is not null; current = current.Alternative)
        {
            yield return current;
        }
    }
}
