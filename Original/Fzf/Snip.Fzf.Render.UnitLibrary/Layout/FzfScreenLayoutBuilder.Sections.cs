using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.PreviewWindow;
using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Render.Borders;

namespace Snip.Fzf.Render.Layout;

/// <summary>The sections around the list: <c>resizeWindows</c>'s <c>inputBorderTop</c>, <c>createInnerWindow</c> and the input, header and footer windows.</summary>
internal sealed partial class FzfScreenLayoutBuilder
{
    private FzfScreenLayout Sections()
    {
        Dictionary<FzfInlineRole, FzfSection> inline = PlaceInlineStacks();
        FzfSection? header = inline.GetValueOrDefault(FzfInlineRole.Header) ?? HeaderSection();
        FzfSection? headerLines = inline.GetValueOrDefault(FzfInlineRole.HeaderLines) ?? HeaderLinesSection();
        FzfSection? footer = inline.GetValueOrDefault(FzfInlineRole.Footer) ?? FooterSection();
        return new FzfScreenLayout(BorderSection(), new FzfSection(Outer, list!.Value, shapes.List), InputSection(), header, headerLines, footer, preview, activePreview, InputLines())
        {
            HeaderLinesInList = HeaderLinesInList(header, headerLines),
            Area = Window(top, left, width, height),
            HasSeparator = rules.HasSeparator,
            ScrollbarColumns = NeedsScrollbarColumn() ? 1 : 0,
        };
    }

    /// <summary>fzf's <c>barCol</c> as a condition.</summary>
    private bool NeedsScrollbarColumn() =>
        settings.HasScrollbar || shapes.List.HasRight() || shapes.Border.HasRight() || (preview is not null && activePreview.Position == FzfPreviewPosition.Right);

    private int InputLines() => settings.Inputless ? 0 : 2 - (rules.NoSeparatorLine ? 1 : 0);

    private int HeaderLinesInList(FzfSection? header, FzfSection? headerLines) => header is null && headerLines is null ? rules.VisibleHeaderLines : 0;

    private FzfSection? BorderSection() =>
        shapes.Border == FzfBorderStyle.None ? null : new FzfSection(insets.BorderRectangle, insets.ContentRectangle, shapes.Border);

    private FzfSection? InputSection()
    {
        if (!hasInputWindow)
        {
            return null;
        }

        int indent = !shapes.Input.HasLeft() && shapes.List.HasLeft() ? FzfLayoutRules.SideColumns : 0;
        return Section(InputBorderTop(), inputBorderHeight, shapes.Input, indent);
    }

    private FzfSection? HeaderSection() => hasHeaderWindow && shapes.Header != FzfBorderStyle.Inline
        ? Section(HeaderTop(), headerBorderHeight, shapes.Header, 0)
        : null;

    private FzfSection? HeaderLinesSection() => hasHeaderLinesWindow && headerLinesShape != FzfBorderStyle.Inline
        ? Section(HeaderLinesTop(), headerLinesHeight, headerLinesShape, 0)
        : null;

    private FzfSection? FooterSection() => settings.FooterLines > 0 && shapes.Footer != FzfBorderStyle.Inline
        ? Section(FooterTop(), footerBorderHeight, shapes.Footer, 0)
        : null;

    /// <summary>A section's border window across the list's width, and fzf's <c>createInnerWindow</c> inside it.</summary>
    private FzfSection Section(int windowTop, int windowHeight, FzfBorderStyle shape, int indent)
    {
        FzfRectangle outer = Outer;
        FzfRectangle window = Window(windowTop, outer.Left, outer.Width, windowHeight);
        int contentWidth = window.Width - FzfLayoutRules.Columns(shape) - indent + (shape.HasRight() ? 1 : 0);
        FzfRectangle content = Window(
            window.Top + (shape.HasTop() ? 1 : 0),
            window.Left + indent + (shape.HasLeft() ? FzfLayoutRules.SideColumns : 0),
            Math.Min(list!.Value.Width + HeaderIndent(shape), contentWidth),
            window.Height - FzfLayoutRules.Lines(shape));
        return new FzfSection(window, content, shape);
    }

    /// <summary>fzf's <c>headerIndentImpl(0, shape)</c>: how far past the list's left a section's text may reach.</summary>
    private int HeaderIndent(FzfBorderStyle shape)
    {
        bool listHasLeft = shapes.List.HasLeft();
        bool skipsListSide = shape.HasLeft() || (shape == FzfBorderStyle.Inline && listHasLeft);
        return listHasLeft && !skipsListSide ? FzfLayoutRules.SideColumns : 0;
    }

    /// <summary>fzf's <c>inputBorderTop</c>: the row the input's border window starts on.</summary>
    private int InputBorderTop() => InputGoesBeforeSeparateHeader() ? InputTopWithHeaderFirst() : InputTopBesideList();

    private bool InputGoesBeforeSeparateHeader()
    {
        bool separateHeader = hasHeaderWindow && shapes.Header != FzfBorderStyle.Inline;
        bool separateHeaderLines = hasHeaderLinesWindow && headerLinesShape != FzfBorderStyle.Inline;
        return settings.HeaderFirst && (separateHeader || separateHeaderLines);
    }

    private int InputTopWithHeaderFirst()
    {
        FzfRectangle outer = Outer;
        int bothHeaders = hasHeaderWindow && hasHeaderLinesWindow ? headerLinesHeight : 0;
        return settings.Layout switch
        {
            FzfLayout.Default => Bottom(outer) + previewNextSize + bothHeaders,
            FzfLayout.Reverse => outer.Top - inputBorderHeight - previewNextSize - bothHeaders,
            _ => Bottom(outer) + previewNextSize,
        };
    }

    private int InputTopBesideList()
    {
        FzfRectangle outer = Outer;
        return settings.Layout switch
        {
            FzfLayout.Default => Bottom(outer) + headerBorderHeight + headerLinesHeight + previewNextSize,
            FzfLayout.Reverse => outer.Top - shrink + footerBorderHeight - previewNextSize,
            _ => Bottom(outer) + headerBorderHeight + previewNextSize,
        };
    }

    private int HeaderTop() => hasInputWindow && settings.HeaderFirst ? HeaderTopPastInput() : HeaderTopBesideList();

    private int HeaderTopPastInput()
    {
        FzfRectangle outer = Outer;
        return settings.Layout switch
        {
            FzfLayout.Reverse => outer.Top - shrink + footerBorderHeight - previewNextSize,
            FzfLayout.ReverseList => Bottom(outer) + inputBorderHeight + previewNextSize,
            _ => Bottom(outer) + inputBorderHeight + headerLinesHeight + previewNextSize,
        };
    }

    private int HeaderTopBesideList()
    {
        FzfRectangle outer = Outer;
        return settings.Layout switch
        {
            FzfLayout.Reverse => outer.Top - headerBorderHeight - headerLinesHeight,
            FzfLayout.ReverseList => Bottom(outer),
            _ => Bottom(outer) + headerLinesHeight,
        };
    }

    private int HeaderLinesTop()
    {
        FzfRectangle outer = Outer;
        if (settings.HeaderFirst && settings.HeaderTextLines == 0)
        {
            return settings.Layout switch
            {
                FzfLayout.Default => Bottom(outer) + inputBorderHeight + previewNextSize,
                FzfLayout.Reverse => outer.Top - headerLinesHeight - inputBorderHeight,
                _ => outer.Top - headerLinesHeight,
            };
        }

        return settings.Layout == FzfLayout.Default ? Bottom(outer) : outer.Top - headerLinesHeight;
    }

    private int FooterTop()
    {
        FzfRectangle outer = Outer;
        return settings.Layout switch
        {
            FzfLayout.Reverse => Bottom(outer),
            FzfLayout.ReverseList => outer.Top - footerBorderHeight - headerLinesHeight,
            _ => outer.Top - footerBorderHeight,
        };
    }

    private static int Bottom(FzfRectangle rectangle) => rectangle.Top + rectangle.Height;
}
