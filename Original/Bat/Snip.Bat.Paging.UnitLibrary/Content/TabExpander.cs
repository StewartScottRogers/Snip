using System.Text;

namespace Snip.Bat.Paging.Content;

/// <summary>
/// Expands tabs to spaces as bat 0.27.0 does once decorations are on (<c>expand_tabs</c> in
/// src/preprocessor.rs): escape sequences are copied and take no width, and the cursor counts UTF-8 bytes.
/// </summary>
public static class TabExpander
{
    /// <summary>
    /// Expands the tabs in <paramref name="text"/>.
    /// </summary>
    /// <param name="text">A stretch of a line.</param>
    /// <param name="width">The tab width; 0 passes tabs through.</param>
    /// <param name="cursor">The column before <paramref name="text"/>, in UTF-8 bytes; advanced past it.</param>
    /// <returns>The text with its tabs expanded.</returns>
    public static string Expand(string text, int width, ref int cursor)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (width == 0)
        {
            cursor += Encoding.UTF8.GetByteCount(text);
            return text;
        }

        StringBuilder output = new(text.Length + 16);
        foreach (EscapeSequenceSegment segment in EscapeSequenceScanner.Scan(text))
        {
            ReadOnlySpan<char> stretch = text.AsSpan(segment.Start, segment.End - segment.Start);
            if (segment.IsText)
            {
                cursor = AppendExpanded(output, stretch, width, cursor);
            }
            else
            {
                output.Append(stretch);
            }
        }

        return output.ToString();
    }

    private static int AppendExpanded(StringBuilder output, ReadOnlySpan<char> text, int width, int cursor)
    {
        int column = cursor;
        ReadOnlySpan<char> rest = text;
        int index;
        while ((index = rest.IndexOf('\t')) >= 0)
        {
            column += Encoding.UTF8.GetByteCount(rest[..index]);
            output.Append(rest[..index]);
            int spaces = width - (column % width);
            column += spaces;
            output.Append(' ', spaces);
            rest = rest[(index + 1)..];
        }

        column += Encoding.UTF8.GetByteCount(rest);
        output.Append(rest);
        return column;
    }
}
