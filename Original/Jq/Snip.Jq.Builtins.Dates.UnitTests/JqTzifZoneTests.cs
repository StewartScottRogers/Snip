namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary>Bytes that are no zone file, or lie about their length, are refused before anything is read by them.</summary>
[TestClass]
public sealed class JqTzifZoneTests
{
    [TestMethod]
    public void Parse_OfEveryShortenedFile_NeitherThrowsNorInventsAZone()
    {
        byte[] file = TzifFixture.NewYork();
        int closing = "\nEST5EDT,M3.2.0,M11.1.0\n".Length;

        for (int length = 0; length < file.Length - closing; length++)
        {
            Assert.IsNull(Parse(file[..length]), $"at {length}");
        }
    }

    [TestMethod]
    [DataRow(20)]
    [DataRow(32)]
    [DataRow(36)]
    [DataRow(40)]
    public void Parse_OfACountPastTheEnd_GivesNothing(int at)
    {
        byte[] file = TzifFixture.Make([], [(0, false, 0)], "UTC\0", version: 0);
        file[at] = 0xFF;

        Assert.IsNull(Parse(file));
    }

    [TestMethod]
    [DataRow(0, "UTC\0")]
    [DataRow(1, "")]
    public void Parse_OfNoTypeOrANameOutsideTheNames_GivesNothing(int types, string names)
    {
        Assert.IsNull(Parse(TzifFixture.Make([], Enumerable.Repeat((0, false, 0), types).ToArray(), names)));
    }

    [TestMethod]
    [DataRow(700_000)]
    [DataRow(-700_000)]
    public void Parse_OfAnOffsetPastAWeek_GivesNothing(int offset)
    {
        Assert.IsNull(Parse(TzifFixture.Make([], [(offset, false, 0)], "UTC\0")));
    }

    [TestMethod]
    public void Parse_OfAChangeToAMissingType_GivesNothing()
    {
        Assert.IsNull(Parse(TzifFixture.Make([(0, 1)], [(0, false, 0)], "UTC\0")));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("\n")]
    [DataRow("xx")]
    [DataRow("\nUTC0")]
    public void Parse_OfNoClosingString_KeepsTheLastType(string footer)
    {
        byte[] file = TzifFixture.Make([(0, 0)], [(3600, false, 0)], "ONE\0");
        byte[] withFooter = [.. file[..^2], .. System.Text.Encoding.ASCII.GetBytes(footer)];

        Assert.AreEqual("ONE", Parse(withFooter)!.At(1).Abbreviation);
    }

    [TestMethod]
    public void Parse_OfAnUnendedName_TakesTheRest()
    {
        Assert.AreEqual("AB", Parse(TzifFixture.Make([], [(0, false, 0)], "AB"))!.StandardName);
    }

    private static JqTzifZone? Parse(byte[] file) => JqTzifZone.Parse(file, JqGlibcZoneText.Parse);
}
