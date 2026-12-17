using System.Buffers;
using System.Globalization;
using System.Text;

namespace Snip.Bat.Paging.Content;

/// <summary>
/// Draws every byte of a line visibly, as bat 0.27.0's <c>--show-all</c> does (<c>replace_nonprintable</c> in
/// src/preprocessor.rs): a space as <c>·</c>, a tab as a box-drawing arrow to its tab stop, a line feed as a
/// symbol followed by the line feed, other control bytes in the chosen notation, a non-ASCII character as
/// <c>\u{hex}</c> and a byte that is not UTF-8 as <c>\xHH</c>.
/// </summary>
public static class NonprintableRenderer
{
    private const int DefaultTabWidth = 4;

    /// <summary>
    /// Renders <paramref name="line"/>.
    /// </summary>
    /// <param name="line">The line's bytes, line ending included.</param>
    /// <param name="tabWidth">The tab width; 0 means 4.</param>
    /// <param name="notation">The notation for control bytes.</param>
    /// <returns>The visible text.</returns>
    public static string Render(ReadOnlySpan<byte> line, int tabWidth, NonprintableNotation notation)
    {
        int width = tabWidth == 0 ? DefaultTabWidth : tabWidth;
        StringBuilder output = new(line.Length * 2);
        int lineIndex = 0;
        int position = 0;
        while (position < line.Length)
        {
            OperationStatus status = Rune.DecodeFromUtf8(line[position..], out Rune rune, out int consumed);
            if (status == OperationStatus.Done)
            {
                lineIndex = AppendRune(output, rune, lineIndex + 1, width, notation);
            }
            else
            {
                AppendInvalidBytes(output, line.Slice(position, consumed));
            }

            position += consumed;
        }

        return output.ToString();
    }

    private static int AppendRune(StringBuilder output, Rune rune, int lineIndex, int width, NonprintableNotation notation)
    {
        int value = rune.Value;
        if (value is > 0x20 and < 0x7F)
        {
            output.Append((char)value);
            return lineIndex;
        }

        if (value >= 0x80)
        {
            output.Append(CultureInfo.InvariantCulture, $"\\u{{{value:x}}}");
            return lineIndex;
        }

        return AppendAsciiControl(output, value, lineIndex, width, notation);
    }

    private static int AppendAsciiControl(StringBuilder output, int value, int lineIndex, int width, NonprintableNotation notation)
    {
        switch (value)
        {
            case ' ':
                output.Append('·');
                return lineIndex;
            case '\t':
                AppendTab(output, width - ((lineIndex - 1) % width));
                return 0;
            case '\n':
                output.Append(notation == NonprintableNotation.Caret ? "^J\n" : "␊\n");
                return 0;
            default:
                AppendControl(output, value, notation);
                return lineIndex;
        }
    }

    private static void AppendTab(StringBuilder output, int tabStop)
    {
        if (tabStop == 1)
        {
            output.Append('↹');
            return;
        }

        output.Append('├').Append('─', tabStop - 2).Append('┤');
    }

    private static void AppendControl(StringBuilder output, int value, NonprintableNotation notation)
    {
        bool isDelete = value == 0x7F;
        if (notation == NonprintableNotation.Caret)
        {
            output.Append('^').Append(isDelete ? '?' : (char)(0x40 + value));
            return;
        }

        output.Append(isDelete ? '\u2421' : (char)(0x2400 + value));
    }

    private static void AppendInvalidBytes(StringBuilder output, ReadOnlySpan<byte> bytes)
    {
        foreach (byte invalid in bytes)
        {
            output.Append(CultureInfo.InvariantCulture, $"\\x{invalid:X2}");
        }
    }
}
