using Snip.Decompression;

namespace Snip.Gdu.Tui.Actions.Viewing.Compressed;

/// <summary>Passes on what a shared decoder gives, with its errors in the words the viewer shows.</summary>
internal static class DecodedSegments
{
    /// <summary>The segments, whose <see cref="CompressedDataException"/> becomes a <see cref="ViewedFileException"/>.</summary>
    /// <param name="segments">The decoder's segments.</param>
    /// <param name="corrupt">What to say of damaged data, which the decoder does not tell more about.</param>
    public static IEnumerable<ReadOnlyMemory<byte>> WithViewedFailures(this IEnumerable<ReadOnlyMemory<byte>> segments, string corrupt)
    {
        using IEnumerator<ReadOnlyMemory<byte>> remaining = segments.GetEnumerator();
        while (MoveNext(remaining, corrupt))
        {
            yield return remaining.Current;
        }
    }

    private static bool MoveNext(IEnumerator<ReadOnlyMemory<byte>> segments, string corrupt)
    {
        try
        {
            return segments.MoveNext();
        }
        catch (CompressedDataException failure)
        {
            throw failure.Error switch
            {
                CompressedDataError.Truncated => ViewedFileException.UnexpectedEnd(),
                CompressedDataError.Corrupt => new ViewedFileException(corrupt),
                _ => new ViewedFileException(failure.Message),
            };
        }
    }
}
