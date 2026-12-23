using System.Text;
using Snip.Bat.Decorations.Style;
using Snip.Bat.Syntax.Selection.Catalogue;

namespace Snip.Bat;

/// <summary>bat's <c>--list-languages</c> once decorations or colour are on (<c>get_languages</c>, src/bin/bat/main.rs):
/// the names padded to the longest, and beside them the extensions, wrapped to the terminal width.</summary>
internal static class BatLanguageTable
{
    private const string Separator = ", ";
    private const string Green = "32";

    /// <summary>Lays the table out.</summary>
    /// <param name="languages">The languages, at least one.</param>
    /// <param name="terminalWidth">The width to wrap to. One too narrow for the names puts each extension on a line of its own.</param>
    /// <param name="coloured">Whether the extensions are green.</param>
    /// <returns>The lines, each ending in <c>\n</c>.</returns>
    public static string Format(IReadOnlyList<ListedLanguage> languages, int terminalWidth, bool coloured)
    {
        int longestName = languages.Max(language => language.Name.Length);
        int patternsWidth = terminalWidth - longestName - 1;
        string? colour = coloured ? Green : null;
        StringBuilder table = new();
        foreach (ListedLanguage language in languages)
        {
            table.Append(language.Name.PadRight(longestName)).Append(' ');
            AppendPatterns(table, language.FilePatterns, longestName + 1, patternsWidth, colour);
            table.Append('\n');
        }

        return table.ToString();
    }

    // As bat does, a pattern counts its UTF-8 bytes and always a separator, and the line breaks before it even when it is
    // the first on its line.
    private static void AppendPatterns(StringBuilder table, IReadOnlyList<string> patterns, int indent, int width, string? colour)
    {
        int used = 0;
        for (int index = 0; index < patterns.Count; index++)
        {
            int added = Encoding.UTF8.GetByteCount(patterns[index]) + Separator.Length;
            if (used + added >= width)
            {
                used = 0;
                table.Append('\n').Append(' ', indent);
            }

            used += added;
            table.Append(DecorationColours.Paint(colour, patterns[index])).Append(index < patterns.Count - 1 ? Separator : string.Empty);
        }
    }
}
