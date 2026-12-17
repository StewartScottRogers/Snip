using Snip.Gdu.Report.Text;
using Snip.Gdu.Scanner;

namespace Snip.Gdu.Report.Json;

/// <summary>Gdu.md's fixture t scanned under /work, and the export gdu 6.0.0 wrote of it with its times replaced by the fixture's.</summary>
internal static class JsonFixtures
{
    /// <summary>The header's timestamp gdu wrote when measured.</summary>
    public const long Timestamp = 1797514316;

    /// <summary>The fixture's modification time, 2020-05-05, in Unix seconds.</summary>
    public const long ModificationTime = 1588636800;

    public static readonly TimeProvider Clock = new FixedTimeProvider(DateTimeOffset.FromUnixTimeSeconds(Timestamp));

    /// <summary>Gdu.md's measured <c>-o - t</c>, the path /work/t and every mtime the fixture's.</summary>
    public static readonly string FixtureTExport =
        "[1,2,{\"progname\":\"gdu\",\"progver\":\"v6.0.0\",\"timestamp\":1797514316},\n" +
        "[{\"name\":\"/work/t\",\"gdu_asize\":6301,\"gdu_dsize\":6301,\"items\":9,\"mtime\":1588636800},\n" +
        "[{\"name\":\".h\",\"gdu_asize\":300,\"gdu_dsize\":300,\"items\":2,\"mtime\":1588636800},\n" +
        "{\"name\":\"h.txt\",\"asize\":300,\"dsize\":300,\"mtime\":1588636800}],\n" +
        "[{\"name\":\"a\",\"gdu_asize\":6000,\"gdu_dsize\":6000,\"items\":4,\"mtime\":1588636800},\n" +
        "{\"name\":\"one.txt\",\"asize\":1000,\"dsize\":1000,\"mtime\":1588636800},\n" +
        "[{\"name\":\"b\",\"gdu_asize\":5000,\"gdu_dsize\":5000,\"items\":2,\"mtime\":1588636800},\n" +
        "{\"name\":\"two.json\",\"asize\":5000,\"dsize\":5000,\"mtime\":1588636800}]],\n" +
        "[{\"name\":\"c\",\"gdu_asize\":1,\"gdu_dsize\":1,\"items\":2,\"mtime\":1588636800},\n" +
        "{\"name\":\"x.yaml\",\"asize\":1,\"dsize\":1,\"mtime\":1588636800}]]]\n";

    /// <summary>Scans paths of an in-memory tree with the real scanner and returns the root.</summary>
    public static async Task<DiskDirectory> ScanAsync(InMemoryScanTree tree, string path)
    {
        ScanOutcome outcome = await new DirectoryScanner(tree, IncludeEverythingScanFilter.Instance, new ScanOptions { Sequential = true }).ScanAsync([path], CancellationToken.None);
        return (DiskDirectory)outcome.Root!;
    }

    /// <summary>Reads an export written as on Linux and fails the test when it is not read.</summary>
    public static DiskDirectory Import(string json)
    {
        JsonImportOutcome outcome = JsonAnalysisReader.Read(json, windows: false);
        Assert.IsNull(outcome.ErrorMessage);
        return outcome.Root!;
    }

    /// <summary>Wraps a root directory array in gdu's header.</summary>
    public static string Document(string rootArray) =>
        "[1,2,{\"progname\":\"gdu\",\"progver\":\"v6.0.0\",\"timestamp\":1797514316},\n" + rootArray + "]\n";
}
