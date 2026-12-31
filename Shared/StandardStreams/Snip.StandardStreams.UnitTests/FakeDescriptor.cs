namespace Snip.StandardStreams;

/// <summary>Takes, or gives, as many bytes at each call as it is told; null says to ask again.</summary>
internal sealed class FakeDescriptor(params int?[] counts) : IStandardDescriptor
{
    public List<byte> Written { get; } = [];

    public int Calls { get; private set; }

    public string? PipeName { get; init; }

    public bool ReaderGoesAfterCounts { get; init; }

    public IOException? FailsWith { get; init; }

    public string? FindPipeName() => PipeName;

    public int? Read(Span<byte> buffer)
    {
        int? count = counts[Calls++];
        buffer[..(count ?? 0)].Fill((byte)'r');
        return count;
    }

    public int Write(ReadOnlySpan<byte> bytes)
    {
        if (FailsWith is not null)
        {
            throw FailsWith;
        }

        if (ReaderGoesAfterCounts && Calls >= counts.Length)
        {
            Calls++;
            throw new OutputReaderGoneException();
        }

        int count = counts[Calls++] ?? 0;
        Written.AddRange(bytes[..count]);
        return count;
    }
}
