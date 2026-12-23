using System.Buffers.Binary;

namespace Snip.Gdu.Scanner.ExclusiveUsage;

/// <summary>
/// The buffer of an <c>FS_IOC_FIEMAP</c> request, from the kernel's <c>linux/fiemap.h</c>: a 32-byte <c>struct fiemap</c>, then
/// room for <see cref="MaximumExtents"/> <c>struct fiemap_extent</c> of 56 bytes. The kernel never writes past that room.
/// </summary>
internal static class ExtentMapRequest
{
    /// <summary>How many extents the kernel may answer at once, as many as gdu asks for.</summary>
    public const int MaximumExtents = 256;

    /// <summary>The bytes before the first extent.</summary>
    public const int HeaderLength = 32;

    /// <summary>The bytes of one extent.</summary>
    public const int ExtentLength = 56;

    /// <summary>The bytes of the whole buffer.</summary>
    public const int Length = HeaderLength + (MaximumExtents * ExtentLength);

    private const uint LastExtent = 0x0001;
    private const uint SharedExtent = 0x2000;

    /// <summary>Asks for the extents from an offset to the end of the file.</summary>
    /// <param name="request">The buffer, <see cref="Length"/> bytes long.</param>
    /// <param name="start">The offset in the file.</param>
    public static void AskFrom(Span<byte> request, ulong start)
    {
        request[..HeaderLength].Clear();
        BinaryPrimitives.WriteUInt64LittleEndian(request, start);
        BinaryPrimitives.WriteUInt64LittleEndian(request[8..], ulong.MaxValue - start);
        BinaryPrimitives.WriteUInt32LittleEndian(request[24..], MaximumExtents);
    }

    /// <summary>Adds up the extents the kernel answered.</summary>
    /// <param name="answer">The buffer the kernel filled.</param>
    /// <param name="totals">The bytes counted so far, to which this answer's are added.</param>
    /// <param name="next">Where the last extent ends, to ask from next; <see langword="null"/> when there are no more extents.</param>
    /// <returns>Whether the answer holds no more extents than there is room for.</returns>
    public static bool TryAddExtents(ReadOnlySpan<byte> answer, ref UsageSplit totals, out ulong? next)
    {
        next = null;
        uint count = BinaryPrimitives.ReadUInt32LittleEndian(answer[20..]);
        if (count > MaximumExtents)
        {
            return false;
        }

        for (int index = 0; index < count; index++)
        {
            ReadOnlySpan<byte> extent = answer.Slice(HeaderLength + (index * ExtentLength), ExtentLength);
            ulong length = BinaryPrimitives.ReadUInt64LittleEndian(extent[16..]);
            uint flags = BinaryPrimitives.ReadUInt32LittleEndian(extent[40..]);
            totals = Add(totals, unchecked((long)length), (flags & SharedExtent) != 0);
            bool isLast = (flags & LastExtent) != 0;
            next = isLast ? null : unchecked(BinaryPrimitives.ReadUInt64LittleEndian(extent) + length);
            if (isLast)
            {
                return true;
            }
        }

        return true;
    }

    private static UsageSplit Add(UsageSplit totals, long length, bool isShared) => unchecked(
        isShared ? totals with { Shared = totals.Shared + length } : totals with { Exclusive = totals.Exclusive + length });
}
