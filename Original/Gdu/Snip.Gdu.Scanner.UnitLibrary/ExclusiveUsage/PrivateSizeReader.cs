using System.Buffers.Binary;

namespace Snip.Gdu.Scanner.ExclusiveUsage;

/// <summary>
/// macOS's way: <c>getattrlist</c>'s <c>ATTR_CMNEXT_PRIVATESIZE</c>, the bytes no APFS clone or snapshot shares. The structures are
/// those of <c>sys/attr.h</c>. Measured on APFS clones, where <c>snip disk</c> gives what gdu 6.0.0 gives (ADR-0264).
/// </summary>
/// <param name="readAttributes">Calls <c>getattrlist</c> with a path, a request and the buffer it fills, and gives 0 or the system's error number.</param>
internal sealed class PrivateSizeReader(Func<string, byte[], byte[], int> readAttributes) : IUsageSplitReader
{
    /// <summary>The bytes of <c>struct attrlist</c>: a count of bit sets, two reserved bytes and five bit sets.</summary>
    public const int RequestLength = 24;

    /// <summary>The bytes of the answer: its length, the five bit sets answered, and an <c>off_t</c>.</summary>
    public const int AnswerLength = 32;

    /// <summary>macOS's <c>EINTR</c>: a signal arrived first.</summary>
    internal const int Interrupted = 4;

    private const ushort BitSetCount = 5;
    private const uint ReturnedAttributes = 0x8000_0000;
    private const uint PrivateSize = 0x0000_0008;

    /// <inheritdoc/>
    public UsageSplit? Read(string path, long diskUsage, out bool fileSystemCannot)
    {
        // As in gdu, an answer without the attribute is about this file alone.
        fileSystemCannot = false;
        byte[] request = new byte[RequestLength];
        BinaryPrimitives.WriteUInt16LittleEndian(request, BitSetCount);
        BinaryPrimitives.WriteUInt32LittleEndian(request.AsSpan(4), ReturnedAttributes);
        BinaryPrimitives.WriteUInt32LittleEndian(request.AsSpan(20), PrivateSize);
        byte[] answer = new byte[AnswerLength];
        int error;
        do
        {
            error = readAttributes(path, request, answer);
        }
        while (error == Interrupted);

        bool isAnswered = error == 0 && (BinaryPrimitives.ReadUInt32LittleEndian(answer.AsSpan(20)) & PrivateSize) != 0;
        return isAnswered ? Split(BinaryPrimitives.ReadInt64LittleEndian(answer.AsSpan(24)), diskUsage) : null;
    }

    private static UsageSplit Split(long privateSize, long diskUsage)
    {
        long exclusive = Math.Min(privateSize, diskUsage);
        return new UsageSplit(exclusive, diskUsage - exclusive);
    }
}
