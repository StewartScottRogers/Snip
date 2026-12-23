namespace Snip.Gdu.Scanner.ExclusiveUsage;

/// <summary>
/// Linux's way: adds up the file's extent map, which marks the extents shared with other files. Holes are in no extent, and
/// a compressed extent counts at its uncompressed length, as in gdu. One answer of the map is held at a time.
/// </summary>
/// <param name="calls">The system calls.</param>
internal sealed class ExtentMapReader(IExtentMapCalls calls) : IUsageSplitReader
{
    /// <summary>Linux's <c>EINTR</c>: a signal arrived first.</summary>
    internal const int Interrupted = 4;

    /// <summary>Linux's <c>ENOTTY</c>: what is behind the descriptor knows no such request.</summary>
    internal const int NoSuchRequest = 25;

    /// <summary>Linux's <c>EOPNOTSUPP</c>: the file system keeps no extent map.</summary>
    internal const int NotSupported = 95;

    /// <inheritdoc/>
    public UsageSplit? Read(string path, long diskUsage, out bool fileSystemCannot)
    {
        fileSystemCannot = false;
        int descriptor = calls.Open(path);
        if (descriptor < 0)
        {
            return null;
        }

        try
        {
            return ReadMap(descriptor, out fileSystemCannot);
        }
        finally
        {
            calls.Close(descriptor);
        }
    }

    private UsageSplit? ReadMap(int descriptor, out bool fileSystemCannot)
    {
        fileSystemCannot = false;
        byte[] request = new byte[ExtentMapRequest.Length];
        UsageSplit totals = default;
        ulong start = 0;
        bool hasMore = true;
        while (hasMore)
        {
            int error = Ask(descriptor, request, start);
            if (error != 0)
            {
                fileSystemCannot = error is NotSupported or NoSuchRequest;
                return null;
            }

            if (!TryAddAnswer(request, ref totals, ref start, out hasMore))
            {
                return null;
            }
        }

        return totals;
    }

    // An answer that does not move on past where it was asked from is refused, as it would be read forever.
    private static bool TryAddAnswer(byte[] answer, ref UsageSplit totals, ref ulong start, out bool hasMore)
    {
        bool fits = ExtentMapRequest.TryAddExtents(answer, ref totals, out ulong? next);
        hasMore = next is not null;
        ulong asked = start;
        start = next.GetValueOrDefault();
        return fits && (!hasMore || start > asked);
    }

    private int Ask(int descriptor, byte[] request, ulong start)
    {
        int error;
        do
        {
            ExtentMapRequest.AskFrom(request, start);
            error = calls.ReadExtents(descriptor, request);
        }
        while (error == Interrupted);

        return error;
    }
}
