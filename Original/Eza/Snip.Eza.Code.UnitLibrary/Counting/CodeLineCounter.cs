namespace Snip.Eza.Code.Counting;

/// <summary>
/// Counts a file's code, comment and blank lines as eza 0.23.5 does, measured from the pinned binary.
/// </summary>
/// <remarks>
/// Each line is read from the left. White space is passed over. Outside a comment, a line token ends the line, a block
/// opener starts a comment that the first closer ends (blocks do not nest, and strings inside one mean nothing), and a
/// <c>"</c> starts a string that ends at the next <c>"</c> without a <c>\</c> before it, or else with the line, in every
/// language; <c>'</c> and <c>`</c> start none, so <c>'/*'</c> opens a comment. Anything else is code. A line with any code
/// is a code line, however much of it is comment. A line ends at a line feed only.
/// </remarks>
internal sealed class CodeLineCounter
{
    private readonly CommentSyntax syntax;
    private string? closer;

    private CodeLineCounter(CommentSyntax syntax) => this.syntax = syntax;

    /// <summary>Counts the lines of a text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="syntax">The comments of its language.</param>
    /// <param name="cancellation">Looked at before each line.</param>
    /// <returns>The counts.</returns>
    /// <exception cref="OperationCanceledException">The count was cancelled.</exception>
    public static CodeLineCounts Count(string text, CommentSyntax syntax, CancellationToken cancellation = default)
    {
        CodeLineCounter counter = new(syntax);
        CodeLineCounts counts = default;
        ReadOnlySpan<char> rest = text;
        while (!rest.IsEmpty)
        {
            cancellation.ThrowIfCancellationRequested();
            int lineFeed = rest.IndexOf('\n');
            ReadOnlySpan<char> line = lineFeed < 0 ? rest : rest[..lineFeed];
            counts += counter.Classify(line);
            rest = lineFeed < 0 ? [] : rest[(lineFeed + 1)..];
        }

        return counts;
    }

    private CodeLineCounts Classify(ReadOnlySpan<char> line)
    {
        if (closer is null && line.IsWhiteSpace())
        {
            return new CodeLineCounts(0, 0, 1);
        }

        return HoldsCode(line) ? new CodeLineCounts(1, 0, 0) : new CodeLineCounts(0, 1, 0);
    }

    // Reads the whole line even once code is found: a comment it opens reaches into the next.
    private bool HoldsCode(ReadOnlySpan<char> line)
    {
        bool holdsCode = false;
        ReadOnlySpan<char> rest = line;
        while (!rest.IsEmpty)
        {
            if (closer is not null)
            {
                rest = AfterBlock(rest);
            }
            else if (StartsLineComment(rest))
            {
                return holdsCode;
            }
            else if (!TryOpenBlock(ref rest))
            {
                holdsCode |= !char.IsWhiteSpace(rest[0]);
                rest = rest[0] == '"' ? AfterString(rest) : rest[1..];
            }
        }

        return holdsCode;
    }

    private ReadOnlySpan<char> AfterBlock(ReadOnlySpan<char> rest)
    {
        int end = rest.IndexOf(closer, StringComparison.Ordinal);
        if (end < 0)
        {
            return [];
        }

        ReadOnlySpan<char> after = rest[(end + closer!.Length)..];
        closer = null;
        return after;
    }

    private bool StartsLineComment(ReadOnlySpan<char> rest)
    {
        foreach (string token in syntax.LineTokens)
        {
            if (rest.StartsWith(token, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private bool TryOpenBlock(ref ReadOnlySpan<char> rest)
    {
        foreach ((string open, string close) in syntax.Blocks)
        {
            if (rest.StartsWith(open, StringComparison.Ordinal))
            {
                closer = close;
                rest = rest[open.Length..];
                return true;
            }
        }

        return false;
    }

    private static ReadOnlySpan<char> AfterString(ReadOnlySpan<char> rest)
    {
        for (int index = 1; index < rest.Length; index++)
        {
            if (rest[index] == '"')
            {
                return rest[(index + 1)..];
            }

            if (rest[index] == '\\')
            {
                index++;
            }
        }

        return [];
    }
}
