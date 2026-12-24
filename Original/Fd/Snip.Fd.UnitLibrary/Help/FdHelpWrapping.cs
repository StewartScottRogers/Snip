using System.Text;

namespace Snip.Fd.Help;

/// <summary>Breaks help text into lines as clap does for fd, measured at every width from 0 to 130 columns.</summary>
internal static class FdHelpWrapping
{
    /// <summary>
    /// Wraps each line of <paramref name="text"/> at its spaces. A word longer than the width stands on a line of its
    /// own, and a line's leading spaces are repeated on the lines it is broken into.
    /// </summary>
    /// <param name="text">The text, its lines separated by line feeds.</param>
    /// <param name="width">The most columns a line may take, the spaces at its end not counted.</param>
    /// <param name="indent">How many spaces to put after every line feed, on empty lines too.</param>
    /// <returns>The wrapped text; its first line is not indented.</returns>
    public static string Wrap(string text, int width, int indent)
    {
        StringBuilder wrapped = new();
        string[] lines = text.Split('\n');
        foreach (string line in lines[..^1])
        {
            int column = AppendWrapped(wrapped, line, width);

            // clap takes a line feed after a space for a word of its own, which no longer fits once the space is past the width.
            if (line.EndsWith(' ') && column > width)
            {
                BreakLine(wrapped, LeadingSpaces(line));
            }

            wrapped.Append('\n');
        }

        AppendWrapped(wrapped, lines[^1], width);

        return wrapped.Replace("\n", "\n" + new string(' ', indent)).ToString();
    }

    /// <summary>Appends one line, wrapped.</summary>
    /// <returns>The columns its last part takes, the spaces at its end counted.</returns>
    private static int AppendWrapped(StringBuilder wrapped, string line, int width)
    {
        string leadingSpaces = LeadingSpaces(line);
        int column = 0;
        int next;
        for (int start = 0; start < line.Length; start = next)
        {
            next = EndOfWord(line, start);
            string word = line[start..next];
            if (start > leadingSpaces.Length && column + word.TrimEnd(' ').Length > width)
            {
                BreakLine(wrapped, leadingSpaces);
                column = leadingSpaces.Length;
            }

            wrapped.Append(word);
            column += word.Length;
        }

        return column;
    }

    private static string LeadingSpaces(string line) => line[..^line.TrimStart(' ').Length];

    /// <summary>The end of the word at <paramref name="start"/> and the spaces after it; leading spaces are a word of their own.</summary>
    private static int EndOfWord(string line, int start)
    {
        int end = start;
        while (end < line.Length && line[end] != ' ')
        {
            end++;
        }

        while (end < line.Length && line[end] == ' ')
        {
            end++;
        }

        return end;
    }

    private static void BreakLine(StringBuilder wrapped, string leadingSpaces)
    {
        while (wrapped.Length > 0 && wrapped[^1] == ' ')
        {
            wrapped.Length--;
        }

        wrapped.Append('\n').Append(leadingSpaces);
    }
}
