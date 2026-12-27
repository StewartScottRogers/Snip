namespace Snip.Jq.Json.Reading;

/// <summary>
/// Cuts an input into the pieces jq-1.8.2 reads it in (<c>jq_util_input_read_more</c> in <c>src/util.c</c>), as
/// measured: a line with its LF, or <see cref="LongestPiece"/> bytes of a longer one and then what completes a UTF-8
/// character cut there. A line is counted when the piece that ends it is read, so what an input's values are read as
/// being on depends on it, and no input, however long its lines, has to be held whole.
/// </summary>
public static class JqInputPieces
{
    /// <summary>The longest piece, but for the bytes that complete a character.</summary>
    public const int LongestPiece = 4091;

    private const int MostCompletingBytes = 3;

    /// <summary>Cuts the blocks an input arrives in into jq's pieces, giving each as soon as its last byte has arrived.</summary>
    /// <param name="blocks">The input, in blocks of any length. A block is not used after the next one is asked for.</param>
    /// <returns>The pieces, each in an array of its own.</returns>
    public static IEnumerable<ReadOnlyMemory<byte>> Cut(IEnumerable<ReadOnlyMemory<byte>> blocks)
    {
        ArgumentNullException.ThrowIfNull(blocks);
        return CutBlocks(blocks);
    }

    private static IEnumerable<ReadOnlyMemory<byte>> CutBlocks(IEnumerable<ReadOnlyMemory<byte>> blocks)
    {
        Piece piece = new();
        foreach (ReadOnlyMemory<byte> block in blocks)
        {
            ReadOnlyMemory<byte> rest = block;
            while (rest.Length > 0)
            {
                rest = rest[piece.Take(rest.Span)..];
                if (piece.IsComplete)
                {
                    yield return piece.Remove();
                }
            }
        }

        if (piece.Length > 0)
        {
            yield return piece.Remove();
        }
    }

    /// <summary>The piece being gathered.</summary>
    private sealed class Piece
    {
        private readonly byte[] bytes = new byte[LongestPiece + MostCompletingBytes];
        private int completing;

        public int Length { get; private set; }

        public bool IsComplete { get; private set; }

        /// <summary>Takes what belongs to this piece from the start of <paramref name="input"/>.</summary>
        /// <returns>How many bytes were taken; none when the piece ended before them.</returns>
        public int Take(ReadOnlySpan<byte> input) => Length < LongestPiece ? TakeOfLine(input) : TakeOfCharacter(input[0]);

        /// <summary>Gives the piece and starts the next one.</summary>
        public byte[] Remove()
        {
            byte[] piece = bytes.AsSpan(0, Length).ToArray();
            Length = 0;
            IsComplete = false;
            return piece;
        }

        private int TakeOfLine(ReadOnlySpan<byte> input)
        {
            int room = Math.Min(input.Length, LongestPiece - Length);
            int newline = input[..room].IndexOf((byte)'\n');
            int taken = newline < 0 ? room : newline + 1;
            input[..taken].CopyTo(bytes.AsSpan(Length));
            Length += taken;
            completing = newline < 0 && Length == LongestPiece ? MissingBytes() : 0;
            IsComplete = newline >= 0 || (Length == LongestPiece && completing == 0);
            return taken;
        }

        private int TakeOfCharacter(byte next)
        {
            bool continues = (next & 0xC0) == 0x80;
            if (continues)
            {
                bytes[Length++] = next;
            }

            completing = continues ? completing - 1 : 0;
            IsComplete = completing == 0;
            return continues ? 1 : 0;
        }

        /// <summary>How many bytes the UTF-8 character at the end of the piece still lacks.</summary>
        private int MissingBytes()
        {
            int lead = Length - 1;
            while (lead > 0 && (bytes[lead] & 0xC0) == 0x80)
            {
                lead--;
            }

            int characterLength = bytes[lead] switch { >= 0xF0 => 4, >= 0xE0 => 3, >= 0xC0 => 2, _ => 1 };
            return Math.Clamp(characterLength - (Length - lead), 0, MostCompletingBytes);
        }
    }
}
