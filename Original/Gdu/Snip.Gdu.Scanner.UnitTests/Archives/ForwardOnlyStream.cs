namespace Snip.Gdu.Scanner.Archives;

/// <summary>A stream that can only be read forward, as a decompressed one, and gives at most 100 bytes at a time.</summary>
internal sealed class ForwardOnlyStream(Stream inner) : ForwardReadStream
{
    public override int Read(Span<byte> buffer) => inner.Read(buffer[..Math.Min(buffer.Length, 100)]);
}
