using System.Globalization;
using System.Text.RegularExpressions;
using Snip.Fzf.Options.Typed.PreviewWindow;
using Snip.Fzf.Terminal.Ansi;

namespace Snip.Fzf.Render.Preview;

/// <summary>
/// Which line of the output the preview starts at, as fzf 0.76.0 works it out (<c>evaluateScrollOffset</c>,
/// <c>followOffset</c>, <c>scrollPreviewTo</c>). An offset counts from zero and never goes above the <c>~N</c> header lines.
/// </summary>
/// <param name="spec">The preview window's layout: its scroll offset, header lines, wrapping and <c>cycle</c>.</param>
/// <param name="height">The rows of the preview's content.</param>
public sealed class FzfPreviewScrolling(FzfPreviewWindowSpec spec, int height)
{
    private static readonly Regex Dropped = new("[^0-9/+-]", RegexOptions.CultureInvariant);
    private static readonly Regex Component = new("[+-][0-9]+|-?/[1-9][0-9]*", RegexOptions.CultureInvariant);

    private readonly int headerLines = HeaderLinesOf(spec);

    /// <summary>
    /// <c>evaluateScrollOffset</c>: the offset <c>+SCROLL[OFFSETS][/DENOM]</c> asks for, before the output is known; zero
    /// without one. Pass it through <see cref="Constrained"/> once there are lines.
    /// </summary>
    /// <param name="expandPlaceholders">Replaces the placeholders of the expression with the current line's fields, quoted or not.</param>
    /// <returns>The offset, zero or more.</returns>
    public int Initial(Func<string, string> expandPlaceholders)
    {
        ArgumentNullException.ThrowIfNull(expandPlaceholders);
        long offset = -1;
        string expression = spec.Scroll is null ? string.Empty : Dropped.Replace(expandPlaceholders(spec.Scroll.Expression), string.Empty);
        foreach (string component in Component.Matches(expression).Select(match => match.Value))
        {
            int slash = component.IndexOf('/', StringComparison.Ordinal);
            if (slash >= 0)
            {
                long denominator = NumberOrZero(component[(slash + 1)..]);
                offset -= denominator == 0 ? 0 : Math.Max(0, height - headerLines) / denominator;
                break;
            }

            offset += NumberOrZero(component);
        }

        return (int)Math.Clamp(offset, 0, int.MaxValue);
    }

    /// <summary>The offset nearest <paramref name="offset"/> that shows a line, not above the header.</summary>
    /// <param name="offset">The offset wanted.</param>
    /// <param name="lineCount">The lines of the output.</param>
    /// <returns>The offset.</returns>
    public int Constrained(long offset, int lineCount) => (int)Math.Max(Math.Min(offset, lineCount - 1L), headerLines);

    /// <summary><c>followOffset</c>: the offset that shows the output's end, as <c>follow</c> keeps it; wrapped lines count with all their rows.</summary>
    /// <param name="lines">The output's lines.</param>
    /// <param name="offset">The offset now; without wrapping, following never goes back above it.</param>
    /// <param name="settings">The wrap sign and tab stop the lines are drawn with.</param>
    /// <param name="width">The columns of the preview's content.</param>
    /// <returns>The offset.</returns>
    public int Following(IReadOnlyList<string> lines, int offset, FzfPreviewSettings settings, int width)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(settings);
        int rows = height - headerLines;
        if (rows <= 0 || lines.Count <= headerLines)
        {
            return headerLines;
        }

        if (!spec.Wrap)
        {
            return Math.Max(offset, lines.Count - rows);
        }

        for (int index = lines.Count - 1; index >= headerLines; index--)
        {
            rows -= RowsOf(lines[index], settings, width);
            if (rows < 0)
            {
                return Math.Min(lines.Count - 1, index + 1);
            }
        }

        return headerLines;
    }

    /// <summary>
    /// <c>scrollPreviewTo</c>: the offset the preview actions scroll to, kept on the output, or carried past either end to the
    /// other one with <c>cycle</c>. Only for a preview <see cref="FzfPreviewPainter.Paint"/> found scrollable.
    /// </summary>
    /// <param name="offset">The offset wanted; may be past either end.</param>
    /// <param name="lineCount">The lines of the output.</param>
    /// <returns>The offset.</returns>
    public int ScrolledTo(long offset, int lineCount)
    {
        long range = (long)lineCount - headerLines;

        // With no line below the header lines fzf 0.76.0 panics here (integer divide by zero, measured); this stays put.
        if (spec.Cycle && range > 0)
        {
            offset = ((offset - headerLines + range) % range) + headerLines;
        }

        return Constrained(offset, lineCount);
    }

    /// <summary>Whether <paramref name="offset"/> shows the output's end, where scrolling turns <c>follow</c> back on (and anywhere else, off).</summary>
    /// <param name="offset">The offset scrolled to.</param>
    /// <param name="lineCount">The lines of the output.</param>
    /// <returns>True when the last line is in view, wrapping left out of account.</returns>
    public bool ShowsEnd(int offset, int lineCount) => offset >= lineCount - ((long)height - headerLines);

    /// <summary>The <c>~N</c> header lines as a line count.</summary>
    internal static int HeaderLinesOf(FzfPreviewWindowSpec spec) => (int)Math.Min(spec.HeaderLines, int.MaxValue);

    /// <summary>Go's <c>strconv.Atoi</c>, with zero for a number too large.</summary>
    private static long NumberOrZero(string digits) => long.TryParse(digits, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long number) ? number : 0;

    private static int RowsFor(int columns, int available) => (columns + available - 1) / available;

    /// <summary><c>previewLineHeight</c>: the rows a line takes when wrapped, as fzf estimates them.</summary>
    private int RowsOf(string line, FzfPreviewSettings settings, int width)
    {
        if (width <= 0)
        {
            return 1;
        }

        int continuationWidth = Math.Max(1, width - settings.WrapSignWidth);
        if (spec.WrapWord)
        {
            return FzfPreviewWordWrap.Split(line, width, settings.WrapSignWidth, settings.Tabstop)
                .Select((part, index) => index == 0 ? RowsFor(WidthOf(part, 0, settings.Tabstop), width) : RowsFor(WidthOf(part, settings.WrapSignWidth, settings.Tabstop), continuationWidth))
                .Sum(rows => Math.Max(1, rows));
        }

        return 1 + RowsFor(Math.Max(0, WidthOf(line, 0, settings.Tabstop) - width), continuationWidth);
    }

    /// <summary><c>ansiLineWidth</c>: the columns a line takes from <paramref name="column"/> on, without its escape sequences and line feed.</summary>
    private static int WidthOf(string line, int column, int tabstop)
    {
        string text = FzfAnsiEscapes.Strip(line.EndsWith('\n') ? line[..^1] : line);
        return FzfPreviewTabs.Expand(text, column, tabstop).EndColumn - column;
    }
}
