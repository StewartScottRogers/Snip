using System.Globalization;
using System.Text;

namespace Snip.Gdu.Tui.Screen;

/// <summary>Turns frames into terminal text: the first one whole, each later one only where it differs.</summary>
/// <param name="depth">The colours the terminal can show.</param>
internal sealed class ScreenWriter(ColourDepth depth)
{
    /// <summary>What starts the screen: the alternate screen, no cursor, no wrapping at the last column, cleared.</summary>
    public const string Enter = "\e[?1049h\e[22;0;0t\e[?25l\e[?7l\e[H\e[2J";

    /// <summary>What gives the terminal back as it was.</summary>
    public const string Leave = "\e[0m\e[?7h\e[?25h\e[2J\e[?1049l\e[23;0;0t";

    /// <summary>What turns the mouse on, as tcell v2.13.10 does: every report off, then buttons, drags and moves, in SGR form.</summary>
    public const string MouseOn = MouseOff + "\e[?1000h\e[?1002h\e[?1003h\e[?1006h";

    /// <summary>What turns the mouse off.</summary>
    public const string MouseOff = "\e[?1000l\e[?1002l\e[?1003l\e[?1006l";

    private const string HideCursor = "\e[?25l";

    private readonly Dictionary<int, int> nearestEntries = [];
    private string cursor = HideCursor;
    private ScreenBuffer? shown;

    // The style the terminal writes in now; null when that is not known.
    private CellStyle? written;

    /// <summary>The text that changes the terminal from the last frame to this one, empty when they are the same.</summary>
    /// <param name="next">The frame to show.</param>
    public string Render(ScreenBuffer next)
    {
        StringBuilder output = new();
        ScreenBuffer previous = shown ?? new ScreenBuffer(0, 0);
        if (previous.Columns != next.Columns || previous.Rows != next.Rows)
        {
            previous = new ScreenBuffer(next.Columns, next.Rows);
            output.Append("\e[0m\e[2J");
        }

        written = null;
        for (int row = 0; row < next.Rows; row++)
        {
            RenderRow(output, previous, next, row);
        }

        RenderCursor(output, next.Cursor);
        shown = next;
        return output.ToString();
    }

    // Drawing moves the cursor, so one that is shown is put back after any change.
    private void RenderCursor(StringBuilder output, (int Row, int Column)? position)
    {
        string wanted = position is (int row, int column) ? string.Create(CultureInfo.InvariantCulture, $"\e[{row + 1};{column + 1}H\e[?25h") : HideCursor;
        if (wanted != cursor || (output.Length > 0 && wanted != HideCursor))
        {
            output.Append(wanted);
        }

        cursor = wanted;
    }

    private void RenderRow(StringBuilder output, ScreenBuffer previous, ScreenBuffer next, int row)
    {
        int cursor = -1;
        for (int column = 0; column < next.Columns; column++)
        {
            ScreenCell cell = next[row, column];
            if (cell == previous[row, column] || cell.Width == 0)
            {
                continue;
            }

            if (cursor != column)
            {
                output.Append(CultureInfo.InvariantCulture, $"\e[{row + 1};{column + 1}H");
            }

            AppendCell(output, cell);
            cursor = column + cell.Width;
        }
    }

    private void AppendCell(StringBuilder output, ScreenCell cell)
    {
        if (written != cell.Style)
        {
            written = cell.Style;
            AppendStyle(output, cell.Style);
        }

        output.Append(cell.Text);
    }

    private void AppendStyle(StringBuilder output, CellStyle style)
    {
        output.Append("\e[0");
        if (style.IsBold)
        {
            output.Append(";1");
        }

        if (depth != ColourDepth.None)
        {
            AppendColour(output, style.Foreground, 30);
            AppendColour(output, style.Background, 40);
        }
        else if (style.Foreground.Kind != TerminalColourKind.Default && PaletteMatcher.IsNearerBlack(style.Foreground))
        {
            output.Append(";7");
        }

        output.Append('m');
    }

    private void AppendColour(StringBuilder output, TerminalColour colour, int firstCode)
    {
        if (colour.Kind == TerminalColourKind.Default)
        {
            return;
        }

        if (colour.Kind == TerminalColourKind.Rgb && depth == ColourDepth.TrueColour)
        {
            output.Append(CultureInfo.InvariantCulture, $";{firstCode + 8};2;{colour.Value >> 16};{(colour.Value >> 8) & 0xFF};{colour.Value & 0xFF}");
            return;
        }

        AppendEntry(output, colour.Kind == TerminalColourKind.Palette ? colour.Value : NearestEntry(colour.Value), firstCode);
    }

    private static void AppendEntry(StringBuilder output, int entry, int firstCode)
    {
        int code = entry < 8 ? firstCode + entry : firstCode + 52 + entry;
        string parameters = entry < 16 ? $";{code}" : $";{firstCode + 8};5;{entry}";
        output.Append(parameters);
    }

    private int NearestEntry(int rgb)
    {
        if (!nearestEntries.TryGetValue(rgb, out int entry))
        {
            entry = PaletteMatcher.Nearest(rgb);
            nearestEntries[rgb] = entry;
        }

        return entry;
    }
}
