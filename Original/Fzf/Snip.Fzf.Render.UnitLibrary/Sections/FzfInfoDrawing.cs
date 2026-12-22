using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Info;
using Snip.Fzf.Render.List;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Sections;

/// <summary>One drawing of the info line in its window: <c>printInfoImpl</c>'s placements over the parts the painter chose.</summary>
/// <param name="window">The input's window.</param>
/// <param name="separator">The separator, of no width when none is drawn.</param>
/// <param name="message">The counter or the command's output.</param>
/// <param name="spinner">The spinner.</param>
/// <param name="prefixStyle">The style of an inline counter's prefix.</param>
/// <param name="styles">The theme's styles.</param>
internal sealed class FzfInfoDrawing(
    FzfSectionWindow window,
    FzfLabelText separator,
    FzfInfoMessage message,
    FzfInfoSpinner spinner,
    CellStyle prefixStyle,
    FzfStyles styles)
{
    private const int InputLine = 0;
    private const int OwnLine = 1;

    private int Width => window.Area.Width;

    private bool HasSeparator => separator.Width > 0;

    /// <summary>Draws the parts as <paramref name="style"/> places them, an inline counter from <paramref name="inputEnd"/>.</summary>
    public void Draw(FzfInfoStyle style, int inputEnd, int tabstop)
    {
        switch (style.Placement)
        {
            case FzfInfoPlacement.Default:
                DrawOnOwnLine();
                break;
            case FzfInfoPlacement.Right:
                DrawRightAligned();
                break;
            case FzfInfoPlacement.Inline:
                DrawInline(style.Prefix, inputEnd, tabstop);
                break;
            case FzfInfoPlacement.InlineRight:
                DrawInlineRight(style.Prefix, inputEnd, tabstop);
                DrawSeparatorLine();
                break;
            default:
                DrawSeparatorLine();
                break;
        }
    }

    private void DrawOnOwnLine()
    {
        if (window.Holds(OwnLine))
        {
            FzfRowWriter writer = window.Clear(OwnLine);
            WriteSpinner(writer);
            writer.Fill(spinner.WidthWithMargin, window.Plain);
            int maxWidth = Width - spinner.WidthWithMargin - 1;
            message.Write(writer, maxWidth, styles.Info);
            WriteSeparatorAfter(writer, maxWidth - message.Length - 1);
        }
    }

    private void DrawRightAligned()
    {
        if (!window.Holds(OwnLine))
        {
            return;
        }

        FzfRowWriter writer = window.Clear(OwnLine);
        int spinnerColumns = spinner.IsSpinning ? spinner.WidthWithMargin : 0;
        int maxWidth = Width - 1 - spinnerColumns;
        int fill = Width - message.LengthWithin(maxWidth) - 2 - spinnerColumns;
        if (fill >= 0)
        {
            WriteSeparator(writer, fill);
        }

        if (spinner.IsSpinning)
        {
            WriteSpinner(writer);
            writer.Write(" ", window.Plain);
        }

        message.WriteRightAligned(writer, maxWidth, styles.Info);
    }

    private void DrawInline(string prefix, int inputEnd, int tabstop)
    {
        FzfRowWriter writer = window.WriterAt(InputLine, inputEnd);
        int column = inputEnd + WritePrefix(writer, prefix, inputEnd, tabstop);
        int maxWidth = Width - column - 1;
        message.Write(writer, maxWidth, styles.Info);
        int length = message.Length;
        if (spinner.IsSpinning && length + spinner.Width < maxWidth)
        {
            writer.Write(" ", window.Plain);
            WriteSpinner(writer);
            length += spinner.WidthWithMargin;
        }

        WriteSeparatorAfter(writer, maxWidth - length - 1);
    }

    private void DrawInlineRight(string prefix, int inputEnd, int tabstop)
    {
        int leadWidth = prefix.Length == 0 ? spinner.WidthWithMargin : FzfDisplayWidth.Of(prefix);
        int start = Math.Max(inputEnd, Width - message.Length - leadWidth - 1);
        FzfRowWriter writer = window.WriterAt(InputLine, start);
        int column = start + (prefix.Length == 0 ? WriteSpinnerWithin(writer, start) : WritePrefix(writer, prefix, start, tabstop));
        message.Write(writer, Width - column - 1, styles.Info);
    }

    /// <summary>The spinner where it fits from <paramref name="column"/>, and its margin where that leaves a column free; gives the columns written.</summary>
    private int WriteSpinnerWithin(FzfRowWriter writer, int column)
    {
        int end = column + spinner.Width;
        if (spinner.Width == 0 || end > Width)
        {
            return 0;
        }

        WriteSpinner(writer);
        if (end >= Width - 1)
        {
            return spinner.Width;
        }

        writer.Write(" ", window.Plain);
        return spinner.WidthWithMargin;
    }

    /// <summary><c>printInfoPrefix</c>: the prefix, cut to the row; gives the columns fzf counts for it.</summary>
    private int WritePrefix(FzfRowWriter writer, string prefix, int column, int tabstop)
    {
        int maxWidth = Width - column;
        writer.Write(FzfSectionText.Fitting(prefix, tabstop, maxWidth), prefixStyle);
        return Math.Min(FzfDisplayWidth.Of(prefix), maxWidth);
    }

    private void WriteSpinner(FzfRowWriter writer) => writer.Write(spinner.Text, spinner.IsSpinning ? styles.Spinner : window.Plain);

    /// <summary>The separator alone on the line past the input.</summary>
    private void DrawSeparatorLine()
    {
        if (HasSeparator && window.Holds(OwnLine))
        {
            WriteSeparator(window.Clear(OwnLine), Width - 1);
        }
    }

    /// <summary>The separator after the counter and a space in the separator's colours, when it has at least a column.</summary>
    private void WriteSeparatorAfter(FzfRowWriter writer, int fill)
    {
        if (fill > 0)
        {
            writer.Write(" ", styles.Separator);
            WriteSeparator(writer, fill);
        }
    }

    /// <summary>The separator over <paramref name="fill"/> columns and a plain space, blanks without one.</summary>
    private void WriteSeparator(FzfRowWriter writer, int fill)
    {
        int end = writer.Column + fill + 1;
        if (HasSeparator)
        {
            separator.WriteRepeated(writer, fill, styles.Separator);
        }

        writer.Fill(end, window.Plain);
    }
}
