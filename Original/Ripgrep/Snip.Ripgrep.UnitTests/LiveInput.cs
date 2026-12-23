using System.Text;

namespace Snip.Ripgrep;

/// <summary>
/// A standard input that is still being written, one part for each read, and that notes what the run had printed when it was
/// about to wait for each part. A run that holds a match back until its input ends is thus caught without a clock.
/// </summary>
/// <param name="printed">Reads what the run has printed so far.</param>
/// <param name="failure">What the read after the last part throws; null when the input just ends there.</param>
/// <param name="parts">The parts.</param>
internal sealed class LiveInput(Func<string> printed, Exception? failure, params string[] parts) : MemoryStream
{
    private int next;

    /// <summary>What had been printed before each read, the one that found the end included.</summary>
    public List<string> PrintedBeforeRead { get; } = [];

    public override int Read(Span<byte> buffer)
    {
        PrintedBeforeRead.Add(printed());
        if (next == parts.Length)
        {
            return failure is null ? 0 : throw failure;
        }

        byte[] part = Encoding.Latin1.GetBytes(parts[next]);
        int copied = Math.Min(part.Length, buffer.Length);
        part.AsSpan(0, copied).CopyTo(buffer);
        parts[next] = parts[next][copied..];
        next += parts[next].Length == 0 ? 1 : 0;
        return copied;
    }

    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));
}
