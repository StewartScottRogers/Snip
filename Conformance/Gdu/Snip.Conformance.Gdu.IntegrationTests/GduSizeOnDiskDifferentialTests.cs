using System.ComponentModel;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Snip.Gdu.Scanner.Windows;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Runs <c>snip disk</c> and the pinned gdu 6.0.0 over the same tree of compressed, sparse and online-only files on Windows, whose
/// attributes each file is given whatever the temporary directory has, and compares exit code, standard output and standard error.
/// </summary>
[TestClass]
[TestCategory("Integration")]
[OSCondition(OperatingSystems.Windows)]
public sealed partial class GduSizeOnDiskDifferentialTests
{
    private const FileAttributes RecallOnOpen = (FileAttributes)0x0010_0000;
    private const int Length = 1_000_000;

    // The form Windows takes without a length limit.
    private const string Verbatim = @"\\?\";

    private static readonly string SnipExecutablePath = Path.Combine(AppContext.BaseDirectory, "snip.exe");

    private static string s_top = string.Empty;

    public TestContext TestContext { get; set; } = null!;

    [ClassInitialize]
    public static void WriteTree(TestContext context)
    {
        s_top = Directory.CreateTempSubdirectory("snip-conformance-gdu-ondisk-").FullName;
        string deep = Path.Join("t", "names", new string('d', 200), new string('e', 200));
        Directory.CreateDirectory(Path.Join(s_top, "t", "sub"));
        Directory.CreateDirectory(Path.Join(s_top, deep));
        File.WriteAllText(Path.Join(s_top, "empty.yaml"), string.Empty);
        NtfsFile.Write(PathOf(@"t\plain"), Length, compressed: false);
        NtfsFile.Write(PathOf(@"t\compressed"), Length, compressed: true);
        NtfsFile.WriteHole(PathOf(@"t\sparse"), 5L << 30);
        NtfsFile.Write(PathOf(@"t\online"), Length, compressed: false);
        File.SetAttributes(PathOf(@"t\online"), RecallOnOpen);
        NtfsFile.Write(PathOf(@"t\sub\tiny"), 5, compressed: true);
        CreateHardLink(PathOf(@"t\sub\hard"), PathOf(@"t\compressed"));
        File.CreateSymbolicLink(PathOf(@"t\sub\link"), PathOf(@"t\compressed"));
        ZipCompressed(PathOf(@"t\sub\packed.zip"));
        NtfsFile.Write(PathOf(@"t\names\short"), 2 * Length, compressed: true);
        NtfsFile.Write(PathOf(Path.Join(deep, "long")), Length, compressed: true);
    }

    [ClassCleanup]
    public static void DeleteTree() => Directory.Delete(Verbatim + s_top, recursive: true);

    [TestMethod]
    [DataRow("-np -o - t")]
    [DataRow("-np -o - --sequential t")]
    [DataRow("-npL -o - t")]
    [DataRow("-np -o - --archive-browsing t")]
    [DataRow("-np -o - t/names")]
    [DataRow("-np -o - t/sub t/names")]
    [DataRow("-np t")]
    [DataRow("-npa t")]
    [DataRow("-np --show-apparent-size t")]
    [DataRow("-np --no-prefix --reverse-sort t")]
    [DataRow("-nps --no-prefix t")]
    [DataRow("-np --no-prefix -t 9 t")]
    [DataRow("-np --no-prefix --depth 3 t")]
    [DataRow("-np --no-prefix t/compressed")]
    [DataRow("-np --no-prefix t/sub/link")]
    [DataRow("-np --no-prefix t/sparse")]
    [DataRow("-np --no-prefix t/online")]
    public async Task Listing_MatchesGdu(string commandLine)
    {
        string[] arguments = commandLine.Split(' ');

        Assert.AreEqual(await RunAsync(GduOrInconclusive(), arguments), await RunAsync(SnipExecutablePath, arguments));
    }

    /// <summary>Each program keeps the tree, in a file or in a database, and both read what each kept.</summary>
    [TestMethod]
    [DataRow("-o", ".json", "-f")]
    [DataRow("--db", ".sqlite", "-r t --db")]
    public async Task KeptTree_OfEitherProgram_IsReadAlikeByBoth(string keep, string extension, string read)
    {
        string gdu = GduOrInconclusive();
        List<string> answers = [];
        foreach (string writer in new[] { gdu, SnipExecutablePath })
        {
            string kept = $"kept-by-{Path.GetFileNameWithoutExtension(writer)}{extension}";
            await RunAsync(writer, ["-np", keep, kept, "t"]);
            string[] arguments = ["-np", "--no-prefix", "--depth", "3", .. read.Split(' '), kept];
            answers.Add(await RunAsync(gdu, arguments));
            answers.Add(await RunAsync(SnipExecutablePath, arguments));
        }

        Assert.StartsWith("0\n", answers[0]);
        Assert.HasCount(1, answers.Distinct(StringComparer.Ordinal), string.Join('\n', answers));
    }

    private static void CreateHardLink(string path, string existing)
    {
        if (CreateHardLinkW(path, existing, 0) == 0)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }
    }

    private static string PathOf(string name) => Verbatim + Path.Join(s_top, name);

    private static void ZipCompressed(string path)
    {
        NtfsFile.Write(path, 0, compressed: true);
        using FileStream file = new(path, FileMode.Open, FileAccess.ReadWrite);
        using (ZipArchive zip = new(file, ZipArchiveMode.Create, leaveOpen: true))
        {
            using Stream content = zip.CreateEntry("inner", CompressionLevel.NoCompression).Open();
            content.Write(new byte[Length]);
        }

        file.Flush(flushToDisk: true);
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

    private async Task<string> RunAsync(string program, string[] arguments)
    {
        string[] command = program == SnipExecutablePath ? ["disk"] : [];
        ProcessCommand run = new(program, [.. command, "--config-file", "empty.yaml", .. arguments], s_top);
        ProcessResult result = await new ChildProcessRunner().RunAsync(run, TestContext.CancellationToken);
        string output = TimeOfWriting().Replace(Encoding.UTF8.GetString(result.StandardOutput.Span), "\"timestamp\":0}", 1);
        return $"{result.ExitCode}\n{output}\n{Encoding.UTF8.GetString(result.StandardError.Span)}";
    }

    [GeneratedRegex("\"timestamp\":[0-9]+}", RegexOptions.CultureInvariant)]
    private static partial Regex TimeOfWriting();

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern int CreateHardLinkW(string path, string existing, nint security);
}
