using System.Text;
using System.Text.RegularExpressions;
using Snip.Bat.Decorations.Style;

namespace Snip.Bat.Pager.Builtin;

/// <summary>One character of a row with the columns it takes, or one escape sequence, which takes none.</summary>
/// <param name="Text">The characters.</param>
/// <param name="Width">The columns.</param>
internal readonly record struct PagerCell(string Text, int Width)
{
    /// <summary>Gets a value indicating whether this is an escape sequence.</summary>
    public bool IsEscape => Text[0] == '\x1b';

    /// <summary>Gets a value indicating whether this is a space.</summary>
    public bool IsSpace => Text == " ";
}

/// <summary>Measures, wraps, crops and highlights rows that hold escape sequences.</summary>
internal static class PagerText
{
    private const string Inverted = "\x1b[7m";
    private const string NotInverted = "\x1b[27m";

    /// <summary>Splits a row into characters and escape sequences.</summary>
    /// <param name="text">The row.</param>
    /// <returns>The cells.</returns>
    public static List<PagerCell> Cells(string text)
    {
        List<PagerCell> cells = [];
        for (int index = 0; index < text.Length;)
        {
            string cell = text.Substring(index, CellLength(text, index));
            cells.Add(new PagerCell(cell, cell[0] == '\x1b' ? 0 : DisplayWidth.Of(cell)));
            index += cell.Length;
        }

        return cells;
    }
    /// <summary>The row without its escape sequences.</summary>
    /// <param name="text">The row.</param>
    /// <returns>What it shows.</returns>
    public static string Visible(string text) => string.Concat(Cells(text).Where(cell => !cell.IsEscape).Select(cell => cell.Text));

    /// <summary>The columns a row takes.</summary>
    /// <param name="text">The row.</param>
    /// <returns>The columns.</returns>
    public static int Width(string text) => Cells(text).Sum(cell => cell.Width);

    /// <summary>Wraps a line at spaces and after hyphens, as minus does through textwrap: the spaces at a break are dropped and a word
    /// wider than a row is cut.</summary>
    /// <param name="line">The line.</param>
    /// <param name="width">The columns of a row.</param>
    /// <returns>The rows, one at least.</returns>
    public static List<string> Wrap(string line, int width)
    {
        RowBuilder rows = new(width);
        foreach (List<PagerCell> word in Words(Cells(line)))
        {
            rows.Add(word);
        }

        return rows.Finish();
    }

    /// <summary>The part of a row from a column on, with every escape sequence kept, so that colours stay right.</summary>
    /// <param name="row">The row.</param>
    /// <param name="left">The first column shown.</param>
    /// <param name="width">The columns shown.</param>
    /// <returns>The part.</returns>
    public static string Crop(string row, int left, int width)
    {
        StringBuilder shown = new();
        int column = 0;
        foreach (PagerCell cell in Cells(row))
        {
            if (cell.IsEscape || (column >= left && column + cell.Width <= left + width))
            {
                shown.Append(cell.Text);
            }

            column += cell.Width;
        }

        return shown.ToString();
    }

    /// <summary>Shows each match of a search in reverse video.</summary>
    /// <param name="row">The row.</param>
    /// <param name="term">The search.</param>
    /// <returns>The row.</returns>
    public static string Highlight(string row, Regex term)
    {
        List<PagerCell> cells = Cells(row);
        bool[] matched = Matched(string.Concat(cells.Where(cell => !cell.IsEscape).Select(cell => cell.Text)), term);
        StringBuilder shown = new();
        int index = 0;
        bool inverted = false;
        foreach (PagerCell cell in cells)
        {
            if (cell.IsEscape)
            {
                shown.Append(cell.Text).Append(inverted ? Inverted : string.Empty); // It may have ended the reverse video.
            }
            else
            {
                shown.Append(Switch(ref inverted, matched[index])).Append(cell.Text);
                index += cell.Text.Length;
            }
        }

        return shown.Append(Switch(ref inverted, false)).ToString();
    }

    // The characters of the escape sequence or code point that starts here.
    private static int CellLength(string text, int index)
    {
        if (text[index] == '\x1b')
        {
            return EscapeLength(text.AsSpan(index));
        }

        return char.IsSurrogatePair(text, index) ? 2 : 1;
    }

    // Which characters belong to a match.
    private static bool[] Matched(string visible, Regex term)
    {
        bool[] matched = new bool[visible.Length];
        foreach (Match match in term.Matches(visible))
        {
            Array.Fill(matched, true, match.Index, match.Length);
        }

        return matched;
    }

    // What turns reverse video on or off, if it has to.
    private static string Switch(ref bool inverted, bool wanted)
    {
        if (wanted == inverted)
        {
            return string.Empty;
        }

        inverted = wanted;
        return wanted ? Inverted : NotInverted;
    }

    // ESC [ to a byte from @ to ~, ESC ] to BEL or ESC \, else ESC and one character. A sequence cut short takes the rest.
    private static int EscapeLength(ReadOnlySpan<char> text) => text.Length < 2 ? 1 : text[1] switch
    {
        '[' => Through(text, text[2..].IndexOfAnyInRange('@', '~'), 1),
        ']' => OscLength(text),
        _ => 2,
    };

    private static int OscLength(ReadOnlySpan<char> text)
    {
        int end = text[2..].IndexOfAny('\a', '\x1b');
        return Through(text, end, end >= 0 && text[end + 2] == '\x1b' ? 2 : 1);
    }

    // The length to the end found after the first two characters, or the whole text without one.
    private static int Through(ReadOnlySpan<char> text, int end, int ending) => end < 0 ? text.Length : Math.Min(end + 2 + ending, text.Length);
    // A word ends after its spaces, or after a hyphen between two letters or digits.
    private static IEnumerable<List<PagerCell>> Words(List<PagerCell> cells)
    {
        List<PagerCell> word = [];
        for (int index = 0; index < cells.Count; index++)
        {
            if (word.Count > 0 && !cells[index].IsSpace && (word[^1].IsSpace || FollowsHyphen(cells, index)))
            {
                yield return word;
                word = [];
            }

            word.Add(cells[index]);
        }

        yield return word;
    }

    private static bool FollowsHyphen(List<PagerCell> cells, int index) =>
        index >= 2 && cells[index - 1].Text == "-" && IsLetterOrDigit(cells[index - 2]) && IsLetterOrDigit(cells[index]);

    private static bool IsLetterOrDigit(PagerCell cell) => char.IsLetterOrDigit(cell.Text, 0);

    private sealed class RowBuilder(int width)
    {
        private readonly List<string> rows = [];
        private readonly List<PagerCell> row = [];
        private int used;

        public void Add(List<PagerCell> word)
        {
            EndRowUnlessRoom(word.Sum(cell => cell.IsSpace ? 0 : cell.Width));
            foreach (PagerCell cell in word)
            {
                EndRowUnlessRoom(cell.IsSpace ? 0 : cell.Width); // Cuts a word wider than a row.
                row.Add(cell);
                used += cell.Width;
            }
        }

        private void EndRowUnlessRoom(int needed)
        {
            if (needed > 0 && used > 0 && used + needed > width)
            {
                EndRow();
            }
        }

        public List<string> Finish()
        {
            EndRow();
            return rows;
        }

        private void EndRow()
        {
            int last = row.FindLastIndex(cell => !cell.IsSpace);
            rows.Add(string.Concat(row.Take(last + 1).Select(cell => cell.Text)));
            row.Clear();
            used = 0;
        }
    }
}
