using System.Text;

namespace Snip.Miller.Formats.Pprint;

/// <summary>Splits the rows of barred PPRINT, Markdown and box tables, which start and end with a bar, into their trimmed cells.</summary>
internal static class TableRowSplitter
{
    /// <summary>Splits a barred PPRINT row at each <c>|</c>; a border line of <c>+</c> and <c>-</c> is not a row.</summary>
    /// <param name="line">The line.</param>
    /// <returns>The cells, or <see langword="null"/> for a border line or a line with no <c>|</c>.</returns>
    public static List<string>? SplitBarredRow(string line) =>
        IsRule(line, '+', "-+", minimumLength: 2) ? null : InnerCells(line.Split('|'));

    /// <summary>Splits a Markdown row at each <c>|</c> that is not escaped as <c>\|</c>, unescaping those; the separator line of <c>|</c>, <c>-</c> and spaces is not a row.</summary>
    /// <param name="line">The line.</param>
    /// <returns>The cells, or <see langword="null"/> for the separator line or a line with no <c>|</c>.</returns>
    public static List<string>? SplitMarkdownRow(string line) =>
        IsRule(line, '|', "-| ", minimumLength: 3) ? null : InnerCells(SplitUnescaped(line, '|'));

    /// <summary>Splits a box row at each <c>│</c> that is not escaped as <c>\│</c>, unescaping those; a rule of only box-drawing lines and corners is not a row.</summary>
    /// <param name="line">The line, not empty.</param>
    /// <returns>The cells, or <see langword="null"/> for a rule or a line with no <c>│</c>.</returns>
    public static List<string>? SplitBoxRow(string line) =>
        line.AsSpan().TrimStart("┌┬┐├┼┤└┴┘─").IsEmpty ? null : InnerCells(SplitUnescaped(line, '│'));

    /// <summary>Says whether the line starts and ends with the edge character and has only the inner characters between.</summary>
    private static bool IsRule(string line, char edge, string inner, int minimumLength)
    {
        if (line.Length < minimumLength || line[0] != edge || line[^1] != edge)
        {
            return false;
        }

        return line.AsSpan(1, line.Length - 2).TrimStart(inner).IsEmpty;
    }

    private static List<string>? InnerCells(string[] pieces)
    {
        if (pieces.Length < 2)
        {
            return null;
        }

        List<string> cells = new(pieces.Length - 2);
        for (int index = 1; index < pieces.Length - 1; index++)
        {
            cells.Add(pieces[index].Trim());
        }

        return cells;
    }

    private static string[] SplitUnescaped(string line, char bar)
    {
        if (!line.Contains("\\" + bar, StringComparison.Ordinal))
        {
            return line.Split(bar);
        }

        List<string> pieces = [];
        StringBuilder piece = new();
        for (int index = 0; index < line.Length; index++)
        {
            if (line[index] == bar)
            {
                pieces.Add(piece.ToString());
                piece.Clear();
            }
            else
            {
                index += AppendCharacter(line, index, bar, piece);
            }
        }

        pieces.Add(piece.ToString());
        return [.. pieces];
    }

    /// <summary>Appends the character at the index to the cell, or a bar for an escaped one.</summary>
    /// <returns>How many extra characters were read: one for an escaped bar, else none.</returns>
    private static int AppendCharacter(string line, int index, char bar, StringBuilder piece)
    {
        bool escapedBar = line[index] == '\\' && index + 1 < line.Length && line[index + 1] == bar;
        piece.Append(escapedBar ? bar : line[index]);
        return escapedBar ? 1 : 0;
    }
}
