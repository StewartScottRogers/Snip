namespace Snip.Miller;

[TestClass]
public sealed class MillerTzifAbbreviationsTests
{
    [TestMethod]
    [DataRow(99L, 21_208L, "LMT")]
    [DataRow(100L, 19_800L, "IST")]
    [DataRow(1_500_000_000L, 19_800L, "IST")]
    public void Find_InstantByTheListedChangesAndAfterThem_GivesTheName(long instant, long offset, string expected)
    {
        Assert.AreEqual(expected, MillerTzifAbbreviations.Find(TzifFixture.Kolkata, instant, offset));
    }

    [TestMethod]
    [DataRow("GMT0", 0L, "GMT")]
    [DataRow("<-03>3", -10_800L, "-03")]
    [DataRow("<+0545>-5:45", 20_700L, "+0545")]
    [DataRow("EST5EDT,M3.2.0,M11.1.0", -18_000L, "EST")]
    [DataRow("EST5EDT,M3.2.0,M11.1.0", -14_400L, "EDT")]
    [DataRow("IST-1GMT0,M10.5.0,M3.5.0/1", 0L, "GMT")]
    [DataRow("IST-1GMT0,M10.5.0,M3.5.0/1", 3_600L, "IST")]
    [DataRow("AAA+1:00:30", -3_630L, "AAA")]
    [DataRow("EST5", -14_400L, null)]
    [DataRow("EST5EDT,M3.2.0,M11.1.0", 0L, null)]
    [DataRow("", 0L, null)]
    [DataRow("nonsense", 0L, null)]
    public void Find_AfterTheLastChange_ReadsTheClosingString(string closing, long offset, string? expected)
    {
        byte[] file = TzifFixture.Build([(0, 0)], [(0, 0)], "OLD\0", closing);

        Assert.AreEqual(expected, MillerTzifAbbreviations.Find(file, 1_000, offset));
    }

    [TestMethod]
    public void Find_ZoneWithoutChanges_GivesItsFirstType()
    {
        byte[] file = TzifFixture.Build([], [(0, 0)], "UTC\0", "UTC0");

        Assert.AreEqual("UTC", MillerTzifAbbreviations.Find(file, 1_000, 0));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(3)]
    [DataRow(44)]
    [DataRow(60)]
    [DataRow(100)]
    public void Find_FileCutShort_GivesNothing(int length)
    {
        Assert.IsNull(MillerTzifAbbreviations.Find(TzifFixture.Kolkata.AsSpan(0, length), 0, 0));
    }

    [TestMethod]
    [DataRow(0, (byte)'X')]
    [DataRow(4, (byte)0)]
    [DataRow(44 + 32, (byte)0xFF)]
    public void Find_HeaderDamaged_GivesNothing(int at, byte value)
    {
        byte[] file = [.. TzifFixture.Kolkata];
        file[at] = value;

        Assert.IsNull(MillerTzifAbbreviations.Find(file, 0, 0));
    }

    [TestMethod]
    [DataRow((byte)1, (byte)0, "A\0")]
    [DataRow((byte)0, (byte)9, "A\0")]
    [DataRow((byte)0, (byte)0, "A")]
    public void Find_TypeOrNameOutOfReach_GivesNothing(byte type, byte nameAt, string names)
    {
        byte[] file = TzifFixture.Build([(0, type), (10, 0)], [(0, nameAt)], names, "A0");

        Assert.IsNull(MillerTzifAbbreviations.Find(file, 5, 0));
    }
}
