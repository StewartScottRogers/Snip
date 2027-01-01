using System.Globalization;
using System.Text;

namespace Snip.Bat.Pager.Builtin;

/// <summary>One row of the document.</summary>
/// <param name="Text">The row, without a line number.</param>
/// <param name="Line">The index of its line.</param>
/// <param name="StartsLine">Whether it is the first row of that line.</param>
internal readonly record struct PagerRow(string Text, int Line, bool StartsLine);

/// <summary>The text given to the pager, as lines and as the rows they take at the terminal's width, translated from minus's
/// <c>screen</c> module.</summary>
internal sealed class PagerDocument
{
    // minus's LineNumbers::EXTRA_PADDING and the dot.
    private const int NumberPadding = 6;
    private const int TabStop = 8;

    private readonly List<string> lines = [];
    private readonly List<PagerRow> rows = [];
    private readonly List<int> firstRows = [];
    private bool isUnterminated;
    private int columns = 80;

    /// <summary>Gets the rows.</summary>
    public IReadOnlyList<PagerRow> Rows => rows;

    /// <summary>Gets the number of lines.</summary>
    public int LineCount => lines.Count;

    /// <summary>Gets the columns of the widest line.</summary>
    public int WidestLine { get; private set; }

    /// <summary>Gets a value indicating whether line numbers are shown.</summary>
    public bool HasLineNumbers { get; private set; }

    /// <summary>Gets a value indicating whether long lines wrap rather than scroll sideways.</summary>
    public bool Wraps { get; private set; } = true;

    /// <summary>Gets the columns line numbers take.</summary>
    public int NumberColumns => HasLineNumbers ? Digits(lines.Count) + NumberPadding + 1 : 0;

    /// <summary>The first row of a line, or <see langword="null"/> past the last line.</summary>
    /// <param name="line">The line's index.</param>
    /// <returns>The row's index.</returns>
    public int? FirstRowOf(int line) => line >= 0 && line < firstRows.Count ? firstRows[line] : null;

    /// <summary>Adds text, which goes on the last line when that has no line feed yet.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The first row that changed; 0 when every row did.</returns>
    public int Append(string text)
    {
        if (text.Length == 0)
        {
            return rows.Count;
        }

        int digits = Digits(lines.Count);
        int firstLine = lines.Count;
        if (isUnterminated)
        {
            firstLine--;
            text = lines[firstLine] + text;
            lines.RemoveAt(firstLine);
        }

        isUnterminated = !text.EndsWith('\n');
        lines.AddRange(SplitLines(text));
        if (HasLineNumbers && Digits(lines.Count) != digits)
        {
            Reformat();
            return 0;
        }

        return FormatFrom(firstLine);
    }

    /// <summary>Lays the rows out again.</summary>
    /// <param name="width">The terminal's columns.</param>
    /// <param name="lineNumbers">Whether to number the lines.</param>
    /// <param name="wraps">Whether long lines wrap.</param>
    public void Layout(int width, bool lineNumbers, bool wraps)
    {
        (columns, HasLineNumbers, Wraps) = (width, lineNumbers, wraps);
        Reformat();
    }

    /// <summary>What stands before a row's text: nothing, or its line's number in bold, or room for one.</summary>
    /// <param name="row">The row.</param>
    /// <returns>The prefix.</returns>
    public string Prefix(PagerRow row)
    {
        if (!HasLineNumbers)
        {
            return string.Empty;
        }

        int padding = NumberColumns - 1;
        if (!row.StartsLine)
        {
            return new string(' ', padding + 1);
        }

        string number = (row.Line + 1).ToString(CultureInfo.InvariantCulture);
        return new string(' ', padding - number.Length - 1) + "\x1b[1m" + number + ".\x1b[0m ";
    }

    private static int Digits(int number) => number.ToString(CultureInfo.InvariantCulture).Length;

    // As Rust's lines(): a line feed, and the carriage return before it, ends a line.
    private static IEnumerable<string> SplitLines(string text)
    {
        string[] split = text.Split('\n');
        int count = text.EndsWith('\n') ? split.Length - 1 : split.Length;
        return split.Take(count).Select((line, index) => index < split.Length - 1 && line.EndsWith('\r') ? line[..^1] : line);
    }

    // Tabs are written out as the terminal would show them, so that the columns can be counted.
    private static string ExpandTabs(string line)
    {
        if (!line.Contains('\t'))
        {
            return line;
        }

        StringBuilder expanded = new();
        int column = 0;
        foreach (PagerCell cell in PagerText.Cells(line))
        {
            int spaces = TabStop - (column % TabStop);
            expanded.Append(cell.Text == "\t" ? new string(' ', spaces) : cell.Text);
            column += cell.Text == "\t" ? spaces : cell.Width;
        }

        return expanded.ToString();
    }

    private void Reformat()
    {
        WidestLine = 0;
        rows.Clear();
        firstRows.Clear();
        _ = FormatFrom(0);
    }

    private int FormatFrom(int firstLine)
    {
        int firstRow = firstLine < firstRows.Count ? firstRows[firstLine] : rows.Count;
        rows.RemoveRange(firstRow, rows.Count - firstRow);
        firstRows.RemoveRange(firstLine, firstRows.Count - firstLine);
        int available = Math.Max(HasLineNumbers ? columns - NumberColumns - 1 : columns, 1);
        for (int line = firstLine; line < lines.Count; line++)
        {
            string text = ExpandTabs(lines[line]);
            WidestLine = Math.Max(WidestLine, PagerText.Width(text));
            firstRows.Add(rows.Count);
            List<string> wrapped = Wraps ? PagerText.Wrap(text, available) : [text];
            rows.AddRange(wrapped.Select((row, index) => new PagerRow(row, line, index == 0)));
        }

        return firstRow;
    }
}
