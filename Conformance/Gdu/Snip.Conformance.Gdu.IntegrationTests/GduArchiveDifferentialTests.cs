using System.Formats.Tar;
using System.IO.Compression;
using System.Text;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Runs <c>snip disk --archive-browsing</c> and the pinned gdu 6.0.0 on the same zip, jar, tar and tar.gz files, whole,
/// damaged and hostile, and compares exit code, standard output and standard error byte for byte.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class GduArchiveDifferentialTests
{
    private const string EmptyConfigFile = "empty.yaml";

    private static readonly DateTimeOffset Modified = new(2020, 1, 2, 3, 4, 4, TimeSpan.Zero);

    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    private static readonly FixtureTreeBuilder Fixture = NewFixture();

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("-npa t")]
    [DataRow("-npaC t")]
    [DataRow("-npaC --sequential t")]
    [DataRow("-npaC --sequential t/sub")]
    [DataRow("-npa --depth 9 t")]
    [DataRow("-npa -t 5 t/sub")]
    [DataRow("-npaC --sequential -T zip t")]
    [DataRow("-npaC -D scan.db t")]
    [DataRow("-npa --sequential t/a.zip")]
    [DataRow("-npa --sequential t t/sub/..")]
    public async Task ArchiveBrowsing_Listing_MatchesGdu(string commandLine)
    {
        string? gdu = UpstreamEnvironment.Find("gdu", Environment.GetEnvironmentVariable);
        if (gdu is null)
        {
            Assert.Inconclusive($"gdu is not installed: set {UpstreamEnvironment.VariableName("gdu")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-gdu-");
        try
        {
            DifferentialCase differentialCase = new(["disk"], ["--config-file", EmptyConfigFile, "--archive-browsing", .. commandLine.Split(' ')]);
            DifferentialOutcome outcome = await new DifferentialHarness(new ChildProcessRunner(), gdu, SnipExecutablePath)
                .RunAsync(differentialCase, Fixture, Path.Combine(temporary.FullName, "fixture"), TestContext.CancellationToken);

            Assert.IsTrue(outcome.IsMatch, $"gdu {string.Join(' ', differentialCase.Arguments)}{Environment.NewLine}{outcome.DifferenceReport}");
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    private static FixtureTreeBuilder NewFixture()
    {
        byte[] zip = Zip("inner/big", "inner/deeper/x", "top", "../../up", "/abs", "C:/drive", "back\\slash", "folder/");
        FixtureTreeBuilder fixture = new FixtureTreeBuilder()
            .AddFile(EmptyConfigFile, string.Empty)
            .AddFile("t/a.zip", zip)
            .AddFile("t/B.JAR", [.. new byte[700], .. zip])
            .AddFile("t/cut.zip", zip[..^9])
            .AddFile("t/not.zip", "hello")
            .AddFile("t/empty.zip", string.Empty)
            .AddFile("t/empty.tar", string.Empty)
            .AddFile("t/empty.tgz", string.Empty);
        foreach (TarEntryFormat format in new[] { TarEntryFormat.V7, TarEntryFormat.Ustar, TarEntryFormat.Pax, TarEntryFormat.Gnu })
        {
            byte[] tar = Tar(format);
            byte[] compressed = Gzip(tar);
            fixture
                .AddFile($"t/{format}.tar", tar)
                .AddFile($"t/sub/{format}.tar.gz", compressed)
                .AddFile($"t/sub/two-{format}.tgz", [.. Gzip(tar[..700]), .. Gzip(tar[700..])])
                .AddFile($"t/cut-{format}.tar", tar[..1100])
                .AddFile($"t/cut-{format}.tgz", compressed[..(compressed.Length / 2)])
                .AddFile($"t/followed-{format}.tgz", [.. Gzip(tar[..^1024]), 1, 2, 3]);
        }

        return fixture;
    }

    private static byte[] Zip(params string[] paths)
    {
        using MemoryStream bytes = new();
        using (ZipArchive zip = new(bytes, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (string path in paths)
            {
                ZipArchiveEntry entry = zip.CreateEntry(path);
                entry.LastWriteTime = Modified;
                using Stream content = entry.Open();
                content.Write(path.EndsWith('/') ? [] : new byte[path.Length * 100]);
            }
        }

        return bytes.ToArray();
    }

    private static byte[] Tar(TarEntryFormat format)
    {
        TarEntryType file = format == TarEntryFormat.V7 ? TarEntryType.V7RegularFile : TarEntryType.RegularFile;
        bool holdsLongPaths = format is TarEntryFormat.Pax or TarEntryFormat.Gnu;
        using MemoryStream bytes = new();
        using (TarWriter tar = new(bytes, format, leaveOpen: true))
        {
            Write(tar, format, TarEntryType.Directory, "folder/", 0);
            Write(tar, format, file, "folder/big", 1500);
            Write(tar, format, file, holdsLongPaths ? new string('l', 90) + "/" + new string('m', 90) : "short", 3);
            Write(tar, format, TarEntryType.SymbolicLink, "link", 0);
            Write(tar, format, TarEntryType.HardLink, "hard", 0);
            Write(tar, format, file, "../../up", 1);
            Write(tar, format, file, "/abs/p", 2);
        }

        return bytes.ToArray();
    }

    private static void Write(TarWriter tar, TarEntryFormat format, TarEntryType type, string path, int size)
    {
        TarEntry entry = format switch
        {
            TarEntryFormat.V7 => new V7TarEntry(type, path),
            TarEntryFormat.Ustar => new UstarTarEntry(type, path),
            TarEntryFormat.Gnu => new GnuTarEntry(type, path),
            _ => new PaxTarEntry(type, path),
        };
        entry.ModificationTime = Modified;
        if (type is TarEntryType.SymbolicLink or TarEntryType.HardLink)
        {
            entry.LinkName = "folder/big";
        }
        else if (size > 0)
        {
            entry.DataStream = new MemoryStream(Encoding.ASCII.GetBytes(new string('x', size)));
        }

        tar.WriteEntry(entry);
    }

    private static byte[] Gzip(byte[] content)
    {
        using MemoryStream compressed = new();
        using (GZipStream gzip = new(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            gzip.Write(content);
        }

        return compressed.ToArray();
    }
}
