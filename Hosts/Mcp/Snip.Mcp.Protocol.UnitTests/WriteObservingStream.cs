namespace Snip.Mcp.Protocol;

/// <summary>An output stream that calls back before it keeps each write.</summary>
internal sealed class WriteObservingStream(Action beforeWrite) : MemoryStream
{
    public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
    {
        beforeWrite();
        return base.WriteAsync(buffer, cancellationToken);
    }
}
