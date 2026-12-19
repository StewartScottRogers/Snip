using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.PreviewWindow;
using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Render.Borders;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Layout;

/// <summary>
/// fzf 0.76.0's <c>Terminal.resizeWindows</c>, translated: the lines each section reserves, then the preview, the
/// list, and the input, header, header lines and footer around it. Its fields are <c>resizeWindows</c>'s locals.
/// </summary>
internal sealed partial class FzfScreenLayoutBuilder
{
    private readonly TerminalSize screen;
    private readonly FzfLayoutRules rules;
    private readonly FzfLayoutSettings settings;
    private readonly FzfSectionShapes shapes;
    private readonly List<FzfInlineSlot> inlineTop = [];
    private readonly List<FzfInlineSlot> inlineBottom = [];
    private FzfInsets insets = null!;
    private int top;
    private int left;
    private int width;
    private int height;
    private int availableLines;
    private int shift;
    private int shrink;
    private int inputBorderHeight;
    private int headerBorderHeight;
    private int headerLinesHeight;
    private int footerBorderHeight;
    private bool hasHeaderWindow;
    private bool hasHeaderLinesWindow;
    private FzfBorderStyle headerLinesShape;
    private bool hasInputWindow;
    private int inlineTopLines;
    private int inlineBottomLines;
    private int innerTop;
    private int innerLeft;
    private int innerWidth;
    private int innerHeight;
    private bool listStickToRight;
    private int previewNextSize;
    private FzfRectangle? listBorder;
    private FzfRectangle? list;
    private FzfSection? preview;
    private FzfPreviewWindowSpec activePreview;

    /// <summary>Starts a layout of <paramref name="screen"/> by <paramref name="rules"/>.</summary>
    public FzfScreenLayoutBuilder(TerminalSize screen, FzfLayoutRules rules)
    {
        this.screen = screen;
        this.rules = rules;
        settings = rules.Settings;
        shapes = rules.Shapes;
        activePreview = settings.Preview;
    }

    private bool HasListBorder => shapes.List != FzfBorderStyle.None;

    /// <summary>The list's outer window: its border's, or the list window itself without one.</summary>
    private FzfRectangle Outer => listBorder ?? list!.Value;

    /// <summary>Lays the sections out.</summary>
    public FzfScreenLayout Build()
    {
        PlaceInsideMarginAndPadding();
        ReserveInput();
        ReserveHeaderAndFooter();
        PlaceListBorderInside();
        listStickToRight = ListSticksToRight();
        if (rules.NeedPreviewWindow)
        {
            ResizePreview(settings.Preview);
        }

        PlaceListWithoutPreview();
        return Sections();
    }

    /// <summary>
    /// fzf's <c>listStickToRight</c>: the list takes one more column, its scroll bar beside the right side of the border
    /// around the finder, when no section border inside has a right side of its own.
    /// </summary>
    private bool ListSticksToRight() =>
        shapes.Border.HasRight() && !shapes.List.HasRight() && !shapes.Input.HasRight() && !HeaderHasRightSide();

    private bool HeaderHasRightSide() => settings.HeaderVisible && shapes.Header.HasRight() && rules.VisibleHeaderLines > 0;

    /// <summary>Widens the list and the space beside the preview by a column when the list sticks to the right.</summary>
    private void WidenWhenStickingToRight()
    {
        if (listStickToRight)
        {
            innerWidth++;
            width++;
        }
    }

    /// <summary>fzf's <c>Constrain</c>: <paramref name="value"/> no more than <paramref name="maximum"/>, then no less than <paramref name="minimum"/>.</summary>
    internal static int Constrain(int value, int minimum, int maximum) => Math.Max(Math.Min(value, maximum), minimum);

    /// <summary>A window as fzf's renderer creates one: a negative width or height becomes zero.</summary>
    internal static FzfRectangle Window(int top, int left, int width, int height) => new(top, left, Math.Max(0, width), Math.Max(0, height));

    private void PlaceInsideMarginAndPadding()
    {
        (int minimumWidth, int minimumHeight) = rules.MinimumArea();
        insets = FzfInsets.From(screen, shapes.Border, settings.Margin, settings.Padding, minimumWidth, minimumHeight);
        FzfEdges margin = insets.MarginWithBorder;
        FzfEdges padding = insets.Padding;
        top = margin.Top + padding.Top;
        left = margin.Left + padding.Left;
        width = screen.Columns - margin.Left - margin.Right - padding.Left - padding.Right;
        height = screen.Rows - margin.Top - margin.Bottom - padding.Top - padding.Bottom;
        availableLines = height;
    }

    private void ReserveInput()
    {
        hasHeaderWindow = rules.HasHeaderWindow();
        (hasHeaderLinesWindow, headerLinesShape) = rules.HeaderLinesWindow();
        FzfPreviewWindowSpec effective = EffectivePreview();
        hasInputWindow = !settings.Inputless && rules.HasInputWindow(effective.Position, hasHeaderWindow, hasHeaderLinesWindow);
        int inputWindowHeight = rules.NoSeparatorLine ? 1 : 2;
        if (hasInputWindow)
        {
            inputBorderHeight = ReserveLines(shapes.Input, inputWindowHeight, settings.Layout == FzfLayout.Reverse);
        }
        else if (!settings.Inputless)
        {
            availableLines -= inputWindowHeight;
        }

        ReservePreviewLines(effective);
    }

    /// <summary>A preview above or below keeps at least its least height from the list.</summary>
    private void ReservePreviewLines(FzfPreviewWindowSpec effective)
    {
        if (rules.NeedPreviewWindow && FzfLayoutRules.IsVertical(effective.Position))
        {
            availableLines -= rules.MinimumPreviewSize(effective).Height;
        }
    }

    /// <summary>The preview layout the threshold chain settles on, walked before the preview is placed.</summary>
    private FzfPreviewWindowSpec EffectivePreview()
    {
        FzfPreviewWindowSpec current = settings.Preview;
        if (!rules.NeedPreviewWindow)
        {
            return current;
        }

        while (HasThreshold(current) && PreviewSize(current).Size < current.Threshold)
        {
            current = current.Alternative!;
            if (current.Hidden)
            {
                break;
            }
        }

        return current;
    }

    private static bool HasThreshold(FzfPreviewWindowSpec spec) => spec.Size.Value != 0 && spec.Threshold > 0 && spec.Alternative is not null;

    private void ReserveHeaderAndFooter()
    {
        bool reverse = settings.Layout == FzfLayout.Reverse;
        if (hasHeaderWindow)
        {
            int headerWindowHeight = rules.VisibleHeaderLines - (hasHeaderLinesWindow ? settings.HeaderLines : 0);
            headerBorderHeight = Reserve(shapes.Header, headerWindowHeight, FzfInlineRole.Header, reverse);
        }

        if (hasHeaderLinesWindow)
        {
            headerLinesHeight = Reserve(headerLinesShape, settings.HeaderLines, FzfInlineRole.HeaderLines, settings.Layout != FzfLayout.Default);
        }

        if (settings.FooterLines > 0)
        {
            footerBorderHeight = Reserve(shapes.Footer, settings.FooterLines, FzfInlineRole.Footer, false);
            shift += reverse ? 0 : footerBorderHeight;
        }

        inlineTopLines = InlineLines(inlineTop);
        inlineBottomLines = InlineLines(inlineBottom);
    }

    /// <summary>Takes a section's lines, with its border, from the lines left; an inline section goes inside the list's border instead.</summary>
    private int Reserve(FzfBorderStyle shape, int lines, FzfInlineRole role, bool shifts)
    {
        if (shape != FzfBorderStyle.Inline)
        {
            return ReserveLines(shape, lines, shifts);
        }

        AddInline(lines, role);
        return 0;
    }

    /// <summary>Takes a section's lines and its border's from the lines left, moving the list down when the section sits above it.</summary>
    private int ReserveLines(FzfBorderStyle shape, int lines, bool shifts)
    {
        int reserved = Constrain(FzfLayoutRules.Lines(shape) + lines, 0, availableLines);
        shift += shifts ? reserved : 0;
        shrink += reserved;
        availableLines -= reserved;
        return reserved;
    }

    private void PlaceListBorderInside()
    {
        innerTop = top;
        innerLeft = left;
        innerWidth = width;
        innerHeight = height;
        FzfBorderStyle shape = shapes.List;
        innerTop += shape.HasTop() ? 1 : 0;
        innerHeight -= FzfLayoutRules.Lines(shape);
        innerLeft += shape.HasLeft() ? FzfLayoutRules.SideColumns : 0;
        innerWidth -= (shape.HasLeft() ? FzfLayoutRules.SideColumns : 0) + (shape.HasRight() ? 1 : 0);
    }

    /// <summary>fzf's <c>innerBorderFn</c>: the list's border window, moved and shortened by the sections beside it.</summary>
    private void PlaceListBorder(int borderTop, int borderLeft, int borderWidth, int borderHeight)
    {
        if (HasListBorder)
        {
            listBorder = Window(borderTop + shift, borderLeft, borderWidth, borderHeight - shrink);
        }
    }

    /// <summary>The list window, <paramref name="lessLines"/> shorter and <paramref name="down"/> lower for a preview above, <paramref name="right"/> across for one on the left.</summary>
    private void PlaceList(int down, int right, int lessColumns, int lessLines) => list = Window(
        innerTop + down + shift + inlineTopLines,
        innerLeft + right,
        innerWidth - lessColumns,
        innerHeight - lessLines - shrink - inlineTopLines - inlineBottomLines);

    private void PlaceListWithoutPreview()
    {
        if (list is not null)
        {
            return;
        }

        WidenWhenStickingToRight();
        PlaceListBorder(top, left, width, height);
        PlaceList(0, 0, 0, 0);
    }
}
