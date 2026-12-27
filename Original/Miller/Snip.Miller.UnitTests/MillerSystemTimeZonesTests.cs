namespace Snip.Miller;

[TestClass]
public sealed class MillerSystemTimeZonesTests
{
    [TestMethod]
    [DataRow("windows/amd64")]
    [DataRow("linux/amd64")]
    [DataRow("darwin/arm64")]
    public void FindTimeZone_Utc_IsFoundOnEveryPlatform(string platform)
    {
        Assert.AreSame(TimeZoneInfo.Utc, new MillerSystemTimeZones(platform).FindTimeZone("UTC"));
    }

    [TestMethod]
    [DataRow("Asia/Tokyo")]
    [DataRow("Etc/UTC")]
    [DataRow("utc")]
    [DataRow("Tokyo Standard Time")]
    [DataRow("No/Such_Zone")]
    public void FindTimeZone_AnyOtherNameOnWindows_IsNotFound(string name)
    {
        Assert.IsNull(new MillerSystemTimeZones("windows/amd64").FindTimeZone(name));
    }

    [TestMethod]
    [DataRow("linux/amd64", "Asia/Tokyo")]
    [DataRow("darwin/arm64", "Asia/Tokyo")]
    public void FindTimeZone_IanaNameElsewhere_GivesTheZone(string platform, string name)
    {
        Assert.AreEqual(TimeSpan.FromHours(9), new MillerSystemTimeZones(platform).FindTimeZone(name)?.BaseUtcOffset);
    }

    [TestMethod]
    [DataRow("linux/amd64", "asia/tokyo")]
    [DataRow("linux/amd64", "utc")]
    [DataRow("linux/amd64", "Tokyo Standard Time")]
    [DataRow("darwin/arm64", "Tokyo Standard Time")]
    [DataRow("linux/amd64", "No/Such_Zone")]
    public void FindTimeZone_NameTheDatabaseDoesNotHoldElsewhere_IsNotFound(string platform, string name)
    {
        Assert.IsNull(new MillerSystemTimeZones(platform).FindTimeZone(name));
    }

    /// <summary>.NET finds <c>asia/tokyo</c> once it has read <c>Asia/Tokyo</c>, whatever the file system, so each platform is asked for that first.</summary>
    [TestMethod]
    public void FindTimeZone_OtherLetterCaseOfAZoneAlreadyRead_IsFoundExceptOnLinux()
    {
        MillerSystemTimeZones linux = new("linux/amd64");
        MillerSystemTimeZones macOs = new("darwin/arm64");

        Assert.IsNotNull(linux.FindTimeZone("Asia/Tokyo"));
        Assert.IsNull(linux.FindTimeZone("asia/tokyo"));
        Assert.IsNotNull(macOs.FindTimeZone("asia/tokyo"));
    }

    [TestMethod]
    [DataRow("../secret")]
    [DataRow("Asia/../../secret")]
    [DataRow("/etc/localtime")]
    [DataRow(@"\secret")]
    [DataRow("secret\0")]
    public void FindAbbreviation_NameThatWouldLeaveTheDatabase_ReadsNoFile(string name)
    {
        using ZoneDatabaseFolder database = new();

        Assert.IsNull(new MillerSystemTimeZones("linux/amd64", database.Zones).FindAbbreviation(name, 200, 19_800));
        Assert.IsNull(new MillerSystemTimeZones("linux/amd64", database.Zones).FindTimeZone(name));
    }

    [TestMethod]
    public void FindAbbreviation_RootedNameOfARealZoneFile_ReadsNoFile()
    {
        using ZoneDatabaseFolder database = new();

        Assert.IsNull(new MillerSystemTimeZones("linux/amd64", database.Zones).FindAbbreviation(database.Secret, 200, 19_800));
    }

    [TestMethod]
    public void FindAbbreviation_ZoneFileInTheDatabase_GivesItsNameAndReadsItOnce()
    {
        using ZoneDatabaseFolder database = new();
        MillerSystemTimeZones zones = new("linux/amd64", database.Zones);

        Assert.AreEqual("IST", zones.FindAbbreviation("Asia/Kolkata", 200, 19_800));
        File.Delete(Path.Combine(database.Zones, "Asia", "Kolkata"));
        Assert.AreEqual("LMT", zones.FindAbbreviation("Asia/Kolkata", 0, 21_208));
    }

    [TestMethod]
    [DataRow("linux/amd64", "Asia/Nowhere")]
    [DataRow("linux/amd64", "Asia")]
    [DataRow("windows/amd64", "Asia/Kolkata")]
    public void FindAbbreviation_NoReadableFileOrNoDatabase_GivesNothing(string platform, string name)
    {
        using ZoneDatabaseFolder database = new();

        Assert.IsNull(new MillerSystemTimeZones(platform, database.Zones).FindAbbreviation(name, 200, 19_800));
    }

    /// <summary>A temporary database holding Asia/Kolkata, with a copy of its file beside the database.</summary>
    private sealed class ZoneDatabaseFolder : IDisposable
    {
        private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("snip-zones-");

        public ZoneDatabaseFolder()
        {
            this.Zones = Path.Combine(this.root.FullName, "zoneinfo");
            this.Secret = Path.Combine(this.root.FullName, "secret");
            Directory.CreateDirectory(Path.Combine(this.Zones, "Asia"));
            File.WriteAllBytes(Path.Combine(this.Zones, "Asia", "Kolkata"), TzifFixture.Kolkata);
            File.WriteAllBytes(this.Secret, TzifFixture.Kolkata);
        }

        public string Zones { get; }

        public string Secret { get; }

        public void Dispose() => this.root.Delete(recursive: true);
    }
}
