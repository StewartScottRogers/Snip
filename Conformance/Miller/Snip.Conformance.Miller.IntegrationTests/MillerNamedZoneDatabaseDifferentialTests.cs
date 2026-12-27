using System.Buffers.Binary;
using System.Text;

namespace Snip.Conformance.Miller;

/// <summary>
/// Compares with the pinned mlr 6.24.0 how the two programs read the time-zone database that <c>ZONEINFO</c> or <c>GOROOT</c>
/// names (ADR-0498). The zones are made up, so no platform's own database has them.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerNamedZoneDatabaseDifferentialTests
{
    private const string Program = """
        end {
          for (zone in ["Snip/Tokyo", "Snip/North", "Snip/South", "Snip/Nowhere"]) {
            for (int i = -40; i <= 70; i += 1) {
              print strftime_local(i * 47712345, "%Y-%m-%d %H:%M:%S %Z %z", zone);
            }
            for (wall in ["1969-06-01 12:00:00", "2024-03-10 02:30:00", "2024-04-07 02:30:00", "2024-10-06 02:30:00", "2024-11-03 01:30:00"]) {
              print localtime2sec(wall, zone);
            }
          }
        }
        """;

    private static readonly byte[] Tokyo = Tzif([], [(32_400, 0)], "JST\0", "JST-9");

    private static readonly byte[] North = Tzif(
        [(-1_000_000_000, 1), (0, 2)], [(-17_762, 0), (-18_000, 4), (-14_400, 8)], "LMT\0EST\0EDT\0", "EST5EDT,M3.2.0,M11.1.0");

    private static readonly byte[] South = Tzif([(0, 1)], [(36_292, 0), (36_000, 4)], "LMT\0AEST\0", "AEST-10AEDT,M10.1.0,M4.1.0/3");

    private static readonly byte[] Zip = StoredZip(("Snip/Tokyo", Tokyo), ("Snip/North", North), ("Snip/South", South));

    private static readonly FixtureTreeBuilder Files = new FixtureTreeBuilder()
        .AddFile("db/Snip/Tokyo", Tokyo)
        .AddFile("db/Snip/North", North)
        .AddFile("db/Snip/South", South)
        .AddFile("zones.zip", Zip)
        .AddFile("go/lib/time/zoneinfo.zip", Zip)
        .AddFile("damaged/Snip/Tokyo", "TZif2 not really")
        .AddFile("damaged.zip", "PK not really a zip file at all");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("db", null)]
    [DataRow("zones.zip", null)]
    [DataRow(null, "go")]
    [DataRow("nowhere", "go")]
    [DataRow("damaged", "go")]
    [DataRow("damaged.zip", "go")]
    [DataRow("nowhere", null)]
    [DataRow("damaged", null)]
    [DataRow("damaged.zip", null)]
    public async Task Run_NamedDatabase_MatchesMlr(string? zoneInfo, string? goRoot)
    {
        ProcessResult result = await this.AssertMatchesAsync(zoneInfo, goRoot, "-n", "put", Program);

        Assert.AreEqual(0, result.ExitCode);
    }

    [TestMethod]
    [DataRow("db", 0)]
    [DataRow("damaged", 1)]
    public async Task Run_TzNamesAZoneOfTheDatabase_MatchesMlr(string zoneInfo, int exitCode)
    {
        ProcessResult result = await this.AssertMatchesAsync(
            zoneInfo, null, "-n", "--tz", "Snip/Tokyo", "put", "end{print strftime_local(0, \"%Y-%m-%d %H %Z\", \"Local\")}");

        Assert.AreEqual(exitCode, result.ExitCode);
    }

    [TestMethod]
    public async Task Run_ProgramSetsZoneInfoBeforeTheFirstZone_MatchesMlr() =>
        await this.AssertMatchesAsync(
            null, null, "-n", "put", "begin{ENV[\"ZONEINFO\"] = \"db\"} end{print strftime_local(0, \"%H %Z\", \"Snip/Tokyo\")}");

    private async Task<ProcessResult> AssertMatchesAsync(string? zoneInfo, string? goRoot, params string[] arguments)
    {
        Dictionary<string, string?> environment = new() { ["ZONEINFO"] = zoneInfo, ["GOROOT"] = goRoot };
        return (await MillerComparer.AssertMatchesOnFilesCountingStartedCommandsAsync(this.TestContext, Files, environment, string.Empty, arguments)).Result;
    }

    /// <summary>A tz database file (TZif, RFC 8536) with an empty version 1 block.</summary>
    private static byte[] Tzif((long At, byte Type)[] changes, (int Offset, byte Name)[] types, string names, string closing)
    {
        using MemoryStream file = new();
        byte[] header = new byte[44];
        "TZif2"u8.CopyTo(header);
        file.Write(header);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(32), changes.Length);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(36), types.Length);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(40), names.Length);
        file.Write(header);
        byte[] number = new byte[8];
        foreach ((long at, _) in changes)
        {
            BinaryPrimitives.WriteInt64BigEndian(number, at);
            file.Write(number);
        }

        foreach ((_, byte type) in changes)
        {
            file.WriteByte(type);
        }

        foreach ((int offset, byte name) in types)
        {
            BinaryPrimitives.WriteInt32BigEndian(number, offset);
            file.Write(number.AsSpan(0, 4));
            file.WriteByte(0);
            file.WriteByte(name);
        }

        file.Write(Encoding.ASCII.GetBytes(names + "\n" + closing + "\n"));
        return file.ToArray();
    }

    /// <summary>A zip of stored entries, as Go's <c>zoneinfo.zip</c> is, with no checksums, which neither program checks.</summary>
    private static byte[] StoredZip(params (string Name, byte[] Data)[] entries)
    {
        using MemoryStream zip = new();
        using MemoryStream directory = new();
        foreach ((string name, byte[] data) in entries)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(name);
            byte[] local = new byte[30];
            BinaryPrimitives.WriteUInt32LittleEndian(local, 0x04034b50);
            BinaryPrimitives.WriteUInt16LittleEndian(local.AsSpan(26), (ushort)bytes.Length);
            byte[] central = new byte[46];
            BinaryPrimitives.WriteUInt32LittleEndian(central, 0x02014b50);
            BinaryPrimitives.WriteUInt32LittleEndian(central.AsSpan(24), (uint)data.Length);
            BinaryPrimitives.WriteUInt16LittleEndian(central.AsSpan(28), (ushort)bytes.Length);
            BinaryPrimitives.WriteUInt32LittleEndian(central.AsSpan(42), (uint)zip.Length);
            directory.Write(central);
            directory.Write(bytes);
            zip.Write(local);
            zip.Write(bytes);
            zip.Write(data);
        }

        byte[] end = new byte[22];
        BinaryPrimitives.WriteUInt32LittleEndian(end, 0x06054b50);
        BinaryPrimitives.WriteUInt16LittleEndian(end.AsSpan(10), (ushort)entries.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(end.AsSpan(12), (uint)directory.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(end.AsSpan(16), (uint)zip.Length);
        zip.Write(directory.ToArray());
        zip.Write(end);
        return zip.ToArray();
    }
}
