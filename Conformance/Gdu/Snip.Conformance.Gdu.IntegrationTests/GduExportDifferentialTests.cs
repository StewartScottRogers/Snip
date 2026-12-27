using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Runs <c>snip disk -o -</c> and the pinned gdu 6.0.0 over the same tree, whole and cut by <c>--summarize</c>,
/// <c>--top</c> and <c>--depth</c>, and over crafted exports given to <c>-f</c>, and compares exit code, standard output and
/// standard error, the time of writing in the export's header aside.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed partial class GduExportDifferentialTests
{
    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("t")]
    [DataRow("-s t")]
    [DataRow("-t 1 t")]
    [DataRow("-t 2 t")]
    [DataRow("-t 99 t")]
    [DataRow("-t -1 t")]
    [DataRow("--depth 1 t")]
    [DataRow("--depth 2 t")]
    [DataRow("--depth 99 t")]
    [DataRow("--depth -1 t")]
    [DataRow("-s -t 1 --depth 1 t")]
    [DataRow("-t 1 --depth 1 t")]
    [DataRow("-t 2 -a --reverse-sort t")]
    [DataRow("--depth 2 -a --reverse-sort t")]
    [DataRow("-t 2 --output-attrs name,items t")]
    [DataRow("-t 1 -T none t")]
    [DataRow("-s -T none t")]
    [DataRow("--depth 1 -T none t")]
    [DataRow("-t 1 t/empty")]
    [DataRow("-s t/empty")]
    [DataRow("-t 3 t/ties")]
    [DataRow("-t 5 t/ties")]
    [DataRow("--depth 1 t/ties")]
    [DataRow("-s t/a/one.txt")]
    [DataRow("-t 1 t/a t/c")]
    [DataRow("--archive-browsing -s t/packed")]
    [DataRow("--archive-browsing -t 2 t/packed")]
    [DataRow("--archive-browsing -t 99 t/packed")]
    [DataRow("--archive-browsing --depth 1 t/packed")]
    [DataRow("--archive-browsing --depth 2 t/packed")]
    [DataRow("--archive-browsing --depth 99 t/packed")]
    public async Task Export_WholeOrCut_MatchesGdu(string commandLine)
    {
        string gdu = GduOrInconclusive();
        using FixtureTree fixture = WriteFixture();
        string[] arguments = ["-np", "-o", "-", .. commandLine.Split(' ')];

        Assert.AreEqual(await RunAsync(fixture, gdu, arguments), await RunAsync(fixture, SnipExecutablePath, arguments));
    }

    [TestMethod]
    [DataRow("-s t")]
    [DataRow("-t 3 t")]
    [DataRow("--depth 2 t")]
    public async Task Export_CutFromTheDatabase_MatchesGdu(string commandLine)
    {
        string gdu = GduOrInconclusive();
        using FixtureTree fixture = WriteFixture();
        await RunAsync(fixture, gdu, ["-np", "--db", "gdu.sqlite", "t"]);
        string[] arguments = ["-np", "--db", "gdu.sqlite", "-r", "-o", "-", .. commandLine.Split(' ')];

        Assert.AreEqual(await RunAsync(fixture, gdu, arguments), await RunAsync(fixture, SnipExecutablePath, arguments));
    }

    // One directory inside another: gdu reads at most 9997 below the top one.
    [TestMethod]
    [DataRow(5000, "{\"name\":\"d\"}", "")]
    [DataRow(5000, "{\"name\":\"d\"}", "-t 1")]
    [DataRow(5000, "{\"name\":\"d\"}", "--depth 3")]
    [DataRow(5000, "{\"name\":\"..\"}", "")]
    [DataRow(9997, "{\"name\":\"d\",\"read_error\":true}", "")]
    [DataRow(9998, "{\"name\":\"d\"}", "")]
    [DataRow(20000, "{\"name\":\"d\"}", "")]
    [DataRow(1, "{\"name\":\"d\",\"asize\":1,\"dsize\":1},{\"name\":\"a\",\"dsize\":9e18},{\"name\":\"b\",\"dsize\":9e18}", "")]
    [DataRow(1, "{\"name\":\"d\"},{\"name\":\"a\",\"dsize\":1e19},{\"name\":\"b\",\"dsize\":-1e300},{\"name\":\"c\",\"dsize\":9223372036854775807},{\"name\":\"e\",\"dsize\":3}", "")]
    [DataRow(1, "{\"name\":\"d\"},{\"name\":\"a\",\"dsize\":1e19},{\"name\":\"e\",\"dsize\":3}", "-s --no-prefix")]
    [DataRow(1, "{\"name\":\"d\"},{\"name\":\"a\",\"dsize\":9223372036854774784},{\"name\":\"b\",\"dsize\":-9.2e18},{\"name\":\"e\",\"dsize\":3}", "-t 2 --no-prefix")]
    // Hard links are counted once per inode number, so the total shows how one past 64 bits was read.
    [DataRow(1, "{\"name\":\"d\"},{\"name\":\"a\",\"ino\":1e20,\"hlnkc\":true,\"dsize\":5},{\"name\":\"b\",\"ino\":18446744073709551615,\"hlnkc\":true,\"dsize\":7},{\"name\":\"c\",\"ino\":18446744073709551616,\"hlnkc\":true,\"dsize\":11},{\"name\":\"e\",\"ino\":9223372036854775808,\"hlnkc\":true,\"dsize\":17}", "-s --no-prefix")]
    public async Task Import_CraftedExport_MatchesGdu(int levels, string deepest, string options)
    {
        string gdu = GduOrInconclusive();
        string export = "[1,2,{\"progname\":\"gdu\"},[{\"name\":\"/r\"}" + string.Concat(Enumerable.Repeat(",[{\"name\":\"d\"}", levels - 1)) + ",[" + deepest + new string(']', levels + 2);
        using FixtureTree fixture = new FixtureTreeBuilder()
            .AddFile("empty.yaml", string.Empty)
            .AddFile("deep.json", export)
            .WriteTo(Path.Combine(Path.GetTempPath(), $"snip-conformance-gdu-import-{Guid.NewGuid():N}"));
        string[] arguments = ["-np", "-f", "deep.json", .. options.Split(' ', StringSplitOptions.RemoveEmptyEntries)];

        Assert.AreEqual(await RunAsync(fixture, gdu, arguments), await RunAsync(fixture, SnipExecutablePath, arguments));
    }

    private static string GduOrInconclusive()
    {
        string? gdu = UpstreamEnvironment.Find("gdu", Environment.GetEnvironmentVariable);
        if (gdu is null)
        {
            Assert.Inconclusive($"gdu is not installed: set {UpstreamEnvironment.VariableName("gdu")} with Set-DifferentialEnvironment.ps1.");
        }

        return gdu;
    }

    private static FixtureTree WriteFixture() => new FixtureTreeBuilder()
        .AddFile("empty.yaml", string.Empty)
        .AddFileOfSize("t/a/one.txt", 1000)
        .AddFileOfSize("t/a/b/two.json", 5000)
        .AddFileOfSize("t/c/x.yaml", 1)
        .AddFileOfSize("t/.h/h.txt", 300)
        .AddDirectory("t/empty/inner")
        .AddFileOfSize("t/ties/a/x2", 10)
        .AddFileOfSize("t/ties/a/x10", 10)
        .AddFileOfSize("t/ties/b/x2", 10)
        .AddFileOfSize("t/ties/b/none", 0)
        .AddFileOfSize("t/ties/x3", 10)
        .AddFile("t/packed/a.zip", Zip("inner/big", "inner/deeper/x", "top"))
        .AddFileOfSize("t/packed/plain", 150)
        .WriteTo(Path.Combine(Path.GetTempPath(), $"snip-conformance-gdu-export-{Guid.NewGuid():N}"));

    private static byte[] Zip(params string[] paths)
    {
        using MemoryStream bytes = new();
        using (ZipArchive zip = new(bytes, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (string path in paths)
            {
                ZipArchiveEntry entry = zip.CreateEntry(path);
                entry.LastWriteTime = new DateTimeOffset(2020, 1, 2, 3, 4, 4, TimeSpan.Zero);
                using Stream content = entry.Open();
                content.Write(new byte[path.Length * 100]);
            }
        }

        return bytes.ToArray();
    }

    // The exit code, standard output without its time of writing, and standard error as one text.
    private async Task<string> RunAsync(FixtureTree fixture, string program, string[] arguments)
    {
        string[] start = program == SnipExecutablePath ? ["disk", "--config-file", "empty.yaml"] : ["--config-file", "empty.yaml"];
        ProcessResult result = await new ChildProcessRunner().RunAsync(new ProcessCommand(program, [.. start, .. arguments], fixture.RootPath), TestContext.CancellationToken);
        string output = TimeOfWriting().Replace(Encoding.UTF8.GetString(result.StandardOutput.Span), "\"timestamp\":0}", 1);
        return $"{result.ExitCode}\n{output}\n{Encoding.UTF8.GetString(result.StandardError.Span)}";
    }

    [GeneratedRegex("\"timestamp\":[0-9]+}", RegexOptions.CultureInvariant)]
    private static partial Regex TimeOfWriting();
}
