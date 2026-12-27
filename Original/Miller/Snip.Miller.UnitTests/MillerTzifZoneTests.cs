using System.Buffers.Binary;

namespace Snip.Miller;

[TestClass]
public sealed class MillerTzifZoneTests
{
    [TestMethod]
    [DataRow(99L, 21_208L, "LMT")]
    [DataRow(100L, 19_800L, "IST")]
    [DataRow(4_000_000_000L, 19_800L, "IST")]
    [DataRow(long.MinValue, 21_208L, "LMT")]
    [DataRow(long.MaxValue, 19_800L, "IST")]
    public void At_FileWithAChange_GivesTheTypeInForce(long instant, long offset, string name)
    {
        Assert.AreEqual((offset, name), MillerTzifZone.Parse(TzifFixture.Kolkata)!.At(instant));
    }

    [TestMethod]
    public void At_AfterTheLastChange_FollowsTheClosingString()
    {
        byte[] file = TzifFixture.Build([(100, 0)], [(-18_000, 0)], "EST\0", "EST5EDT,M3.2.0,M11.1.0");

        Assert.AreEqual((-14_400L, "EDT"), MillerTzifZone.Parse(file)!.At(1_720_000_000));
    }

    [TestMethod]
    public void At_FileWithoutChanges_FollowsItsClosingStringElseItsFirstType()
    {
        byte[] closed = TzifFixture.Build([], [(0, 0)], "UTC\0", "JST-9");
        byte[] open = TzifFixture.Build([], [(3_600, 0)], "CET\0", string.Empty);

        Assert.AreEqual((32_400L, "JST"), MillerTzifZone.Parse(closed)!.At(0));
        Assert.AreEqual((3_600L, "CET"), MillerTzifZone.Parse(open)!.At(0));
    }

    [TestMethod]
    // Type 0 is used by no change, so it is the one before the first.
    [DataRow(new byte[] { 1 }, new byte[] { 0, 0, 0 }, "AAA")]

    // The first change is to daylight time: the standard type listed last before it.
    [DataRow(new byte[] { 2, 0 }, new byte[] { 0, 0, 1 }, "BBB")]

    // None before it is standard: the first standard type of all.
    [DataRow(new byte[] { 1, 0 }, new byte[] { 1, 1, 0 }, "CCC")]

    // No standard type at all: type 0.
    [DataRow(new byte[] { 0 }, new byte[] { 1, 1, 1 }, "AAA")]
    public void At_BeforeTheFirstChange_ChoosesAsGoDoes(byte[] changeTypes, byte[] daylight, string name)
    {
        (long, byte)[] changes = [.. changeTypes.Select((type, index) => (100L + index, type))];
        byte[] file = TzifFixture.Build(changes, [(1, 0), (2, 4), (3, 8)], "AAA\0BBB\0CCC\0", string.Empty, daylight);

        Assert.AreEqual(name, MillerTzifZone.Parse(file)!.At(0).Abbreviation);
    }

    [TestMethod]
    public void At_Version1File_ReadsIts32BitData()
    {
        byte[] file = [.. "TZif"u8, 0, .. new byte[15], .. Counts(times: 1, types: 2, nameBytes: 8), 0, 0, 0, 100, 1,
            0, 0, 0x0e, 0x10, 0, 0, 0, 0, 0x1c, 0x20, 0, 4, .. "AAA\0BBB\0"u8];

        Assert.AreEqual((3_600L, "AAA"), MillerTzifZone.Parse(file)!.At(99));
        Assert.AreEqual((7_200L, "BBB"), MillerTzifZone.Parse(file)!.At(100));
    }

    [TestMethod]
    public void At_NameWithoutItsEndingNul_TakesTheRest()
    {
        byte[] file = TzifFixture.Build([], [(0, 0)], "UTC", string.Empty);

        Assert.AreEqual("UTC", MillerTzifZone.Parse(file)!.At(0).Abbreviation);
    }

    [TestMethod]
    [DataRow("no closing line")]
    [DataRow("\nJST-9")]
    public void At_ClosingStringThatIsNotOnALineOfItsOwn_IsNotRead(string footer)
    {
        byte[] file = TzifFixture.Build([], [(0, 0)], "UTC\0", string.Empty);
        byte[] changed = [.. file.AsSpan(0, file.Length - 2), .. System.Text.Encoding.ASCII.GetBytes(footer)];

        Assert.AreEqual("UTC", MillerTzifZone.Parse(changed)!.At(0).Abbreviation);
    }

    [TestMethod]
    public void Parse_DamagedFiles_GivesNothing()
    {
        byte[] good = TzifFixture.Kolkata;
        byte[] hugeCount = [.. good];
        BinaryPrimitives.WriteUInt32BigEndian(hugeCount.AsSpan(44 + 32), uint.MaxValue);
        byte[][] damaged =
        [
            [],
            "TZif2"u8.ToArray(),
            [.. "PK"u8, .. good],
            good[..44],
            good[..80],
            hugeCount,
            TzifFixture.Build([(100, 1)], [(0, 0)], "UTC\0", string.Empty),
            TzifFixture.Build([], [], string.Empty, string.Empty),
            TzifFixture.Build([], [(0, 4)], "UTC\0", string.Empty),
            TzifFixture.Build([], [(int.MaxValue, 0)], "UTC\0", string.Empty),
            TzifFixture.Build([], [(int.MinValue, 0)], "UTC\0", string.Empty),
        ];

        foreach (byte[] file in damaged)
        {
            Assert.IsNull(MillerTzifZone.Parse(file), Convert.ToHexString(file));
        }
    }

    private static byte[] Counts(int times, int types, int nameBytes)
    {
        byte[] counts = new byte[24];
        BinaryPrimitives.WriteInt32BigEndian(counts.AsSpan(12), times);
        BinaryPrimitives.WriteInt32BigEndian(counts.AsSpan(16), types);
        BinaryPrimitives.WriteInt32BigEndian(counts.AsSpan(20), nameBytes);
        return counts;
    }
}
