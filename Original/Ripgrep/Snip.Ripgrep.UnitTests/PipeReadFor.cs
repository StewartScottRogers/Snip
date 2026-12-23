namespace Snip.Ripgrep;

/// <summary>A pipe whose reader goes away after a number of writes.</summary>
/// <param name="writes">How many writes it still reads.</param>
internal sealed class PipeReadFor(int writes) : MemoryStream
{
    private int left = writes;

    public override void Write(byte[] buffer, int offset, int count) => Write(buffer.AsSpan(offset, count));

    public override void Write(ReadOnlySpan<byte> buffer)
    {
        if (left-- <= 0)
        {
            throw new IOException("The pipe is being closed.");
        }
    }
}
