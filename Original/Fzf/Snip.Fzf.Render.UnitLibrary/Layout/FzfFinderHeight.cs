using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.PreviewWindow;
using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Render.Borders;

namespace Snip.Fzf.Render.Layout;

/// <summary>
/// The rows fzf 0.76.0 draws in for <c>--height</c> and <c>--min-height</c>: its light renderer's
/// <c>maxHeightFunc</c>, <c>evaluateHeight</c>, and the minimum <c>postProcessOptions</c> works out for
/// <c>--min-height=N+</c>.
/// </summary>
public static class FzfFinderHeight
{
    private const int TallPreviewLines = 10;

    /// <summary>
    /// The rows the finder takes on a terminal of <paramref name="terminalRows"/>: all of them full screen;
    /// otherwise the height asked for, at least the lines fzf needs to draw and at most the terminal. An adaptive
    /// height (<c>~</c>) gives its most; shrinking it to the items read is the session's.
    /// </summary>
    /// <param name="terminalRows">The terminal's rows.</param>
    /// <param name="settings">The layout settings.</param>
    /// <returns>The finder's rows.</returns>
    public static int Rows(int terminalRows, FzfLayoutSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (settings.IsFullscreen)
        {
            return terminalRows;
        }

        return Math.Min(terminalRows, Math.Max(Evaluate(terminalRows, settings), LeastRows(settings)));
    }

    /// <summary>
    /// fzf's <c>--min-height</c> in effect: with <c>+</c> and a percentage height, the lines given plus those the
    /// borders, input, header, header lines, a preview above and fixed top and bottom margins and paddings take.
    /// fzf counts two border lines for header lines when no <c>--header-lines-border</c> is given (measured: 16
    /// rows for <c>--height=20% --header-lines=2</c> on 24 rows, 14 with <c>--header-lines-border=none</c>).
    /// </summary>
    internal static int MinimumHeight(FzfLayoutSettings settings)
    {
        FzfMinimumHeight minimum = settings.MinimumHeight;
        if (!minimum.AddsSectionLines)
        {
            return minimum.Lines;
        }

        return settings.Height is { Size: { IsPercent: true, Value: > 0 } } ? minimum.Lines + SectionLines(settings) : -minimum.Lines;
    }

    private static int Evaluate(int terminalRows, FzfLayoutSettings settings)
    {
        FzfHeight height = settings.Height!.Value;
        double size = height.Size.Value;
        if (height.Size.IsPercent)
        {
            size = height.FromTerminalHeight ? 100 - size : size;
            return Math.Max((int)(size * terminalRows / 100.0), MinimumHeight(settings));
        }

        return (int)(height.FromTerminalHeight ? terminalRows - size : size);
    }

    /// <summary>The <c>effectiveMinHeight</c> of <c>maxHeightFunc</c>: what fzf needs to draw, margins aside.</summary>
    private static int LeastRows(FzfLayoutSettings settings)
    {
        FzfPreviewWindowSpec preview = settings.Preview;
        bool previewAboveOrBelow = settings.HasPreviewCommand && preview.Size.Value > 0 && FzfLayoutRules.IsVertical(preview.Position);
        int previewLines = previewAboveOrBelow ? 1 + FzfLayoutRules.Lines(FzfLayoutRules.PreviewBorder(preview, settings.Layout)) : 0;
        return FzfLayoutRules.MinimumHeight + previewLines - (NoSeparatorLine(settings) ? 1 : 0) + FzfLayoutRules.Lines(Defined(settings.Borders.Border));
    }

    private static int SectionLines(FzfLayoutSettings settings)
    {
        FzfBorderStyles borders = settings.Borders;
        int lines = FzfLayoutRules.Lines(Defined(borders.Border)) + FzfLayoutRules.Lines(Defined(borders.List));
        lines += settings.Inputless ? 0 : 1 + FzfLayoutRules.Lines(Defined(borders.Input)) + (NoSeparatorLine(settings) ? 0 : 1);
        lines += settings.HeaderTextLines > 0 ? FzfLayoutRules.Lines(Defined(borders.Header)) + settings.HeaderTextLines : 0;
        lines += settings.HeaderLines > 0 ? HeaderLinesBorderLines(borders.HeaderLines) + settings.HeaderLines : 0;
        lines += TallPreviewAboveLines(settings);
        FzfSides margin = settings.Margin;
        FzfSides padding = settings.Padding;
        return lines + FixedLines(margin.Top) + FixedLines(margin.Bottom) + FixedLines(padding.Top) + FixedLines(padding.Bottom);
    }

    /// <summary>fzf reads an unset header lines border as a shape with every side, and so as two lines.</summary>
    private static int HeaderLinesBorderLines(FzfBorderStyle style) => style == FzfBorderStyle.Undefined ? 2 : FzfLayoutRules.Lines(style);

    /// <summary>A preview above the list adds its border's lines and ten more; fzf counts this for <c>up</c> only.</summary>
    private static int TallPreviewAboveLines(FzfLayoutSettings settings)
    {
        FzfPreviewWindowSpec preview = settings.Preview;
        if (!settings.HasPreviewCommand || preview.Position != FzfPreviewPosition.Up || !FzfLayoutRules.IsVisible(preview))
        {
            return 0;
        }

        FzfBorderStyle border = preview.Border == FzfBorderStyle.Line ? FzfBorderStyle.Top : preview.Border;
        return FzfLayoutRules.Lines(border) + TallPreviewLines;
    }

    private static int FixedLines(FzfSize size) => size.IsPercent ? 0 : (int)size.Value;

    /// <summary>
    /// fzf's <c>Options.noSeparatorLine</c>, which does not know the finder can hide the default separator: a
    /// separator is shown unless the input's own border faces the list or <c>--separator</c> is empty.
    /// </summary>
    private static bool NoSeparatorLine(FzfLayoutSettings settings)
    {
        if (settings.Inputless)
        {
            return true;
        }

        bool separator = settings.Separator is { } text
            ? text.Length > 0
            : !FzfLayoutRules.InputBorderFacesList(settings.Layout, Defined(settings.Borders.Input));
        return FzfLayoutRules.NoSeparatorLineFor(settings.Info, separator);
    }

    private static FzfBorderStyle Defined(FzfBorderStyle style) => style == FzfBorderStyle.Undefined ? FzfBorderStyle.None : style;
}
