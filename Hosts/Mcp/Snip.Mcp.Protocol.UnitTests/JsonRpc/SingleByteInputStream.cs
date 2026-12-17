namespace Snip.Mcp.Protocol.JsonRpc;

/// <summary>An input stream that gives one byte to each read, as a slow pipe can.</summary>
internal sealed class SingleByteInputStream(byte[] content) : MemoryStream(content)
{
    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
        base.ReadAsync(buffer[..1], cancellationToken);
}
