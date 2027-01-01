using Snip.Jq.Json.Values;

namespace Snip.Jq;

/// <summary>
/// The lines of a <c>--run-tests</c> file as jq-1.8.2's <c>jq_test.c</c> reads them, with <c>fgets</c> into 4096
/// bytes: a line keeps its LF, one longer than 4095 bytes comes in pieces, and a NUL ends what is seen of a piece.
/// </summary>
/// <param name="blocks">The file's bytes, in blocks of any length.</param>
internal sealed class JqTestLines(IEnumerable<ReadOnlyMemory<byte>> blocks) : IDisposable
{
    private const int LongestPiece = 4095;

    private readonly IEnumerator<string> pieces = Cut(blocks).GetEnumerator();

    /// <summary>Gets the number of pieces read, which jq's messages give as the line number.</summary>
    public int Number { get; private set; }

    /// <summary>Reads the next line.</summary>
    /// <returns>The line, or <see langword="null"/> at the end.</returns>
    public string? Read()
    {
        if (!pieces.MoveNext())
        {
            return null;
        }

        Number++;
        return pieces.Current;
    }

    /// <summary>Ends the reading, closing what the blocks come from.</summary>
    public void Dispose() => pieces.Dispose();

    private static IEnumerable<string> Cut(IEnumerable<ReadOnlyMemory<byte>> blocks)
    {
        List<byte> piece = new(LongestPiece);
        foreach (ReadOnlyMemory<byte> block in blocks)
        {
            for (int index = 0; index < block.Length; index++)
            {
                byte next = block.Span[index];
                piece.Add(next);
                if (next == '\n' || piece.Count == LongestPiece)
                {
                    yield return Text(piece);
                }
            }
        }

        if (piece.Count > 0)
        {
            yield return Text(piece);
        }
    }

    private static string Text(List<byte> piece)
    {
        int nul = piece.IndexOf(0);
        string text = JqUtf8.Decode(piece.GetRange(0, nul < 0 ? piece.Count : nul).ToArray());
        piece.Clear();
        return text;
    }
}
