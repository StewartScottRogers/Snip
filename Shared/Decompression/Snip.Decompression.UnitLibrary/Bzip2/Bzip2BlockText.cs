namespace Snip.Decompression.Bzip2;

/// <summary>
/// Writes the text of a decoded bzip2 block a buffer at a time: follows the inverse Burrows-Wheeler transform and expands
/// the runs of four equal bytes and a count.
/// </summary>
/// <param name="transform">Each entry's low 8 bits are a byte, its high 24 the index of the entry that follows it.</param>
/// <param name="length">How many entries the block has.</param>
/// <param name="origin">The index of the entry before the first.</param>
/// <param name="randomisation">The changes to undo in a randomised block.</param>
internal sealed class Bzip2BlockText(uint[] transform, int length, int origin, Bzip2Randomisation? randomisation)
{
    private const int LongestRepeat = byte.MaxValue;

    private uint entry = transform[origin];
    private int index;
    private int equalBytes;
    private byte previous;

    /// <summary>Writes the text's next bytes.</summary>
    /// <param name="buffer">Receives them; at least 255 long.</param>
    /// <returns>How many were written; 0 at the end of the text.</returns>
    internal int Read(Span<byte> buffer)
    {
        int count = 0;
        for (; index < length && count <= buffer.Length - LongestRepeat; index++)
        {
            entry = transform[entry >> 8];
            byte value = (byte)(entry ^ (randomisation?.NextMask() ?? 0));
            if (equalBytes == 4)
            {
                buffer.Slice(count, value).Fill(previous);
                count += value;
                equalBytes = 0;
                continue;
            }

            buffer[count++] = value;
            equalBytes = value == previous ? equalBytes + 1 : 1;
            previous = value;
        }

        return count;
    }
}
