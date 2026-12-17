using System.Text;

namespace Snip.Bat.Paging.Content;

/// <summary>
/// Removes ANSI escape sequences from a line as bat 0.27.0's <c>--strip-ansi</c> does (<c>strip_ansi</c> in
/// src/preprocessor.rs), keeping the line ending so an unfinished sequence cannot swallow it.
/// </summary>
public static class AnsiStripper
{
    /// <summary>
    /// Strips <paramref name="line"/>.
    /// </summary>
    /// <param name="line">The decoded line, line ending included.</param>
    /// <returns>The line without its escape sequences.</returns>
    public static string Strip(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        int bodyLength = BodyLength(line);
        string body = line[..bodyLength];
        StringBuilder output = new(line.Length);
        foreach (EscapeSequenceSegment segment in EscapeSequenceScanner.Scan(body))
        {
            if (segment.IsText)
            {
                output.Append(body, segment.Start, segment.End - segment.Start);
            }
        }

        return output.Append(line, bodyLength, line.Length - bodyLength).ToString();
    }

    private static int BodyLength(string line)
    {
        if (line.EndsWith("\r\n", StringComparison.Ordinal))
        {
            return line.Length - 2;
        }

        return line.EndsWith('\n') ? line.Length - 1 : line.Length;
    }
}
