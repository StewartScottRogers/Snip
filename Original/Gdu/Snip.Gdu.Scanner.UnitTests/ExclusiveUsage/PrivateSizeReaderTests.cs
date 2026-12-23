using System.Buffers.Binary;

namespace Snip.Gdu.Scanner.ExclusiveUsage;

/// <summary><c>getattrlist</c> answers built by hand from macOS's <c>sys/attr.h</c>: no Mac has been measured.</summary>
[TestClass]
public sealed class PrivateSizeReaderTests
{
    [TestMethod]
    [DataRow(0, 0, 8192)]
    [DataRow(4096, 4096, 4096)]
    [DataRow(8192, 8192, 0)]
    [DataRow(9999, 8192, 0)]
    public void Read_PrivateSize_SplitsTheUsageAndNeverExceedsIt(long privateSize, long exclusive, long shared)
    {
        byte[]? asked = null;
        int calls = 0;
        PrivateSizeReader reader = new((path, request, answer) =>
        {
            Assert.AreEqual("/f", path);
            Assert.HasCount(32, answer);
            asked = request;
            Answer(answer, 0x8, privateSize);
            return calls++ == 0 ? PrivateSizeReader.Interrupted : 0;
        });

        UsageSplit? split = reader.Read("/f", 8192, out bool fileSystemCannot);

        Assert.AreEqual(new UsageSplit(exclusive, shared), split);
        Assert.IsFalse(fileSystemCannot);
        Assert.AreEqual(2, calls);
        Assert.AreEqual("050000000000008000000000000000000000000008000000", Convert.ToHexString(asked!));
    }

    [TestMethod]
    [DataRow(45, 0x8u)]
    [DataRow(0, 0u)]
    public void Read_RefusedOrNotReported_GivesNothing(int error, uint returned)
    {
        PrivateSizeReader reader = new((_, _, answer) =>
        {
            Answer(answer, returned, 5);
            return error;
        });

        Assert.IsNull(reader.Read("/f", 8192, out bool fileSystemCannot));
        Assert.IsFalse(fileSystemCannot);
    }

    private static void Answer(byte[] answer, uint returned, long privateSize)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(answer, 32);
        BinaryPrimitives.WriteUInt32LittleEndian(answer.AsSpan(20), returned);
        BinaryPrimitives.WriteInt64LittleEndian(answer.AsSpan(24), privateSize);
    }
}
