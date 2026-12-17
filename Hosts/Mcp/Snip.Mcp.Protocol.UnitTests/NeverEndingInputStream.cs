namespace Snip.Mcp.Protocol;

/// <summary>An input stream that gives its content and then waits for more, as a connected client's does.</summary>
internal sealed class NeverEndingInputStream(byte[] content) : MemoryStream(content)
{
    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        int count = await base.ReadAsync(buffer, cancellationToken);
        if (count == 0)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }

        return count;
    }
}
