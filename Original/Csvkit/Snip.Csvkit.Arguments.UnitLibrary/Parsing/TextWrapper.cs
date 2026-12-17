using System.Text.RegularExpressions;

namespace Snip.Csvkit.Arguments.Parsing;

/// <summary>
/// CPython 3.14's <c>textwrap.wrap</c> with the settings argparse uses: break on hyphens,
/// break long words, drop whitespace at line ends, no indent and no line limit. argparse has
/// already collapsed the text's whitespace, so tabs never reach it.
/// </summary>
internal static class TextWrapper
{
    private const string Whitespace = @"[\t\n\x0b\x0c\r\x20]";
    private const string NoWhitespace = @"[^\t\n\x0b\x0c\r\x20]";
    private const string WordPunctuation = @"[\w!""'&.,?]";
    private const string Letter = @"[^\d\W]";

    // textwrap.TextWrapper.wordsep_re, Lib/textwrap.py lines 78-95.
    private static readonly Regex WordSeparator = new(
        "(" + Whitespace + "+"
        + "|(?<=" + WordPunctuation + ")-{2,}(?=\\w)"
        + "|" + NoWhitespace + "+?(?:"
        + "-(?:(?<=" + Letter + "{2}-)|(?<=" + Letter + "-" + Letter + "-))(?=" + Letter + "-?" + Letter + ")"
        + "|(?=" + Whitespace + "|\\z)"
        + "|(?<=" + WordPunctuation + ")(?=-{2,}\\w)"
        + "))",
        RegexOptions.CultureInvariant);

    /// <summary>
    /// Wraps <paramref name="text"/>, which has no whitespace at either end, into lines at most
    /// <paramref name="width"/> (at least 1) long.
    /// </summary>
    internal static List<string> Wrap(string text, int width)
    {
        List<string> chunks = [.. WordSeparator.Split(text).Where(chunk => chunk.Length > 0).Reverse()];
        List<string> lines = [];
        while (chunks.Count > 0)
        {
            if (lines.Count > 0 && IsBlank(chunks[^1]))
            {
                chunks.RemoveAt(chunks.Count - 1);
            }

            List<string> line = FillLine(chunks, width);
            if (IsBlank(line[^1]))
            {
                line.RemoveAt(line.Count - 1);
            }

            lines.Add(string.Concat(line));
        }

        return lines;
    }

    private static List<string> FillLine(List<string> chunks, int width)
    {
        List<string> line = [];
        int length = 0;
        while (chunks.Count > 0 && length + chunks[^1].Length <= width)
        {
            length += chunks[^1].Length;
            line.Add(chunks[^1]);
            chunks.RemoveAt(chunks.Count - 1);
        }

        if (chunks.Count > 0 && chunks[^1].Length > width)
        {
            BreakLongWord(chunks, line, width - length);
        }

        return line;
    }

    // textwrap.TextWrapper._handle_long_word, Lib/textwrap.py lines 197-236.
    private static void BreakLongWord(List<string> chunks, List<string> line, int spaceLeft)
    {
        if (spaceLeft <= 0)
        {
            return;
        }

        string chunk = chunks[^1];
        int end = spaceLeft;
        int hyphen = chunk.LastIndexOf('-', spaceLeft - 1, spaceLeft);
        if (hyphen > 0 && chunk[..hyphen].Any(character => character != '-'))
        {
            end = hyphen + 1;
        }

        line.Add(chunk[..end]);
        chunks[^1] = chunk[end..];
    }

    private static bool IsBlank(string chunk) => PythonText.Strip(chunk).Length == 0;
}
