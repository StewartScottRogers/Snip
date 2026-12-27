using Snip.Command.Abstractions;
using Snip.UserSettings;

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

    private const string Program = "end{print strftime_local(0, \"%Y-%m-%d %H %Z\", \"Asia/Tokyo\")}";

    private static readonly byte[] Tokyo = TzifFixture.Build([], [(32_400, 0)], "JST\0", "JST-9");

    [TestMethod]
    [DataRow("ZONEINFO folder")]
    [DataRow("ZONEINFO zip")]
    [DataRow("GOROOT")]
    public void Run_DatabaseNamedOnWindows_FindsItsZonesAsMlrDoes(string how)
    {
        using ZoneFolder folder = new();
        folder.Add("Asia/Tokyo", Tokyo);
        string zip = folder.Add("lib/time/zoneinfo.zip", ZipFixture.Stored(("Asia/Tokyo", Tokyo)));
        MillerSystemTimeZones zones = how switch
        {
            "ZONEINFO folder" => Windows(folder.Root),
            "ZONEINFO zip" => Windows(zip),
            _ => Windows(null, folder.Root),
        };

        Assert.AreEqual((0, "1970-01-01 09 JST\n", string.Empty), Run(zones, "-n", "put", Program));
        Assert.AreEqual((0, "1970-01-01 09 JST\n", string.Empty), Run(zones, "-n", "--tz", "Asia/Tokyo", "put", "end{print strftime_local(0, \"%Y-%m-%d %H %Z\", \"Local\")}"));
    }

    [TestMethod]
    [DataRow("nowhere")]
    [DataRow("other")]
    [DataRow("damaged")]
    [DataRow("damaged.zip")]
    public void Run_ZoneInfoThatDoesNotGiveTheZone_FallsBackToGoRootAsMlrDoes(string zoneInfo)
    {
        using ZoneFolder folder = new();
        folder.Add("other/Asia/Kolkata", TzifFixture.Kolkata);
        folder.Add("damaged/Asia/Tokyo", "TZif2 not really"u8.ToArray());
        folder.Add("damaged.zip", "PK not really a zip file at all"u8.ToArray());
        folder.Add("go/lib/time/zoneinfo.zip", ZipFixture.Stored(("Asia/Tokyo", Tokyo)));
        string database = folder.Root + "/" + zoneInfo;

        Assert.AreEqual((0, "1970-01-01 09 JST\n", string.Empty), Run(Windows(database, folder.Root + "/go/"), "-n", "put", Program));
        Assert.AreEqual((0, "(error)\n", string.Empty), Run(Windows(database), "-n", "put", Program));
    }

    [TestMethod]
    public void FindDatabaseZone_UserSettingsAreIgnored_ReadsNeitherVariable()
    {
        using ZoneFolder folder = new();
        folder.Add("Asia/Tokyo", Tokyo);
        folder.Add("lib/time/zoneinfo.zip", ZipFixture.Stored(("Asia/Tokyo", Tokyo)));
        MillerSystemTimeZones zones = new("windows/amd64", readZoneInfo: () => throw new AssertFailedException("read"), goRoot: folder.Root);

        using IDisposable ignoring = UserSettingsGate.StartIgnoring();

        Assert.IsNull(zones.FindDatabaseZone("Asia/Tokyo"));
    }

    [TestMethod]
    public void FindDatabaseZone_ReadsZoneInfoAndTheZonesFileOnce()
    {
        using ZoneFolder folder = new();
        string file = folder.Add("Asia/Tokyo", Tokyo);
        int reads = 0;
        MillerSystemTimeZones zones = new("windows/amd64", readZoneInfo: () => ++reads == 1 ? folder.Root : null);

        Assert.IsNotNull(zones.FindDatabaseZone("Asia/Tokyo"));
        File.Delete(file);
        Assert.IsNotNull(zones.FindDatabaseZone("Asia/Tokyo"));
        Assert.IsNull(zones.FindDatabaseZone("Asia/Nowhere"));
        Assert.AreEqual(1, reads);
    }

    /// <summary>Spellings without end of one file must not fill the memory, so past the limit they are read again.</summary>
    [TestMethod]
    public void FindDatabaseZone_PastTheCacheLimit_StillFindsTheZone()
    {
        using ZoneFolder folder = new();
        folder.Add("Asia/Tokyo", Tokyo);
        MillerSystemTimeZones zones = Windows(folder.Root);
        for (int slashes = 1; slashes <= 2_100; slashes++)
        {
            Assert.IsNotNull(zones.FindDatabaseZone("Asia" + new string('/', slashes) + "Tokyo"));
        }
    }

    [TestMethod]
    public void FindAbbreviation_PastTheCacheLimit_StillReadsTheFile()
    {
        using ZoneDatabaseFolder database = new();
        MillerSystemTimeZones zones = new("linux/amd64", database.Zones);
        for (int slashes = 1; slashes <= 2_100; slashes++)
        {
            Assert.AreEqual("IST", zones.FindAbbreviation("Asia" + new string('/', slashes) + "Kolkata", 200, 19_800));
        }
    }

    /// <summary>Go looks under <c>GOROOT</c> only for what the system's database lacks.</summary>
    [TestMethod]
    public void FindDatabaseZone_NameTheSystemHas_IsNotTakenFromGoRoot()
    {
        using ZoneFolder folder = new();
        folder.Add("lib/time/zoneinfo.zip", ZipFixture.Stored(("UTC", Tokyo), ("No/Such_Zone", Tokyo)));
        MillerSystemTimeZones zones = new("linux/amd64", goRoot: folder.Root);

        Assert.IsNull(zones.FindDatabaseZone("UTC"));
        Assert.IsNotNull(zones.FindDatabaseZone("No/Such_Zone"));
    }

    private static MillerSystemTimeZones Windows(string? zoneInfo, string? goRoot = null) =>
        new("windows/amd64", readZoneInfo: () => zoneInfo, goRoot: goRoot);

    private static (int ExitCode, string Output, string Error) Run(MillerSystemTimeZones zones, params string[] arguments)
    {
        FakeMillerSystem fake = new();
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = new MillerCommand(fake.System with { TimeZones = zones }, fake.PortedVerbs)
            .Run(new SnipInvocation(arguments, TextReader.Null, output, error, CancellationToken.None));
        return (exitCode, output.ToString(), error.ToString());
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
