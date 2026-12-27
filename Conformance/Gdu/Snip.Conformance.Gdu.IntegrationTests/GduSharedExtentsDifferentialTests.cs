using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Runs <c>snip disk --exclusive-size</c> and the pinned gdu 6.0.0 on files that share their data on the disk, and compares exit
/// code, standard output and standard error byte for byte, and both with what the file system itself says (ADR-0264).
/// </summary>
/// <remarks>
/// Only some disks can clone a file. The Linux job of <c>.github/workflows/integration.yml</c> mounts an XFS and a btrfs disk and
/// names them in <c>SNIP_TEST_XFS_DIRECTORY</c> and <c>SNIP_TEST_BTRFS_DIRECTORY</c>, which only this class reads; elsewhere the
/// temporary directory is used where it can clone, as APFS can. What cannot run ends Inconclusive and says why.
/// </remarks>
[TestClass]
[TestCategory("Integration")]
[OSCondition(OperatingSystems.Linux | OperatingSystems.OSX)]
public sealed partial class GduSharedExtentsDifferentialTests
{
    private const string Temporary = "temporary";
    private const string EmptyConfigFile = "empty.yaml";
    private const string Compressed = "compressed/";
    private const int Whole = ClonedFiles.FileLength / 1024;
    private const int Part = ClonedFiles.PartLength / 1024;

    private static readonly TimeSpan SettleTimeout = TimeSpan.FromSeconds(30);

    private static readonly string[] CommandLines =
    [
        "-np --no-prefix --depth 3 t",
        "-np --no-prefix --exclusive-size t",
        "-np --no-prefix --exclusive-size --depth 3 t",
        "-npa --no-prefix --exclusive-size --depth 3 t",
        "-npL --no-prefix --exclusive-size --depth 3 t",
        "-np --no-prefix --exclusive-size --sequential --depth 3 t",
        "-np --no-prefix --exclusive-size -t 9 t/middle",
        "-np --no-prefix --exclusive-size -s t",
        "-np --exclusive-size -s t",
        "-np --no-prefix --exclusive-size t/whole/clone",
        "-np --no-prefix --exclusive-size t/middle/clone",
        "-np --exclusive-size -o - t",
        "-np --exclusive-size -o - t outside",
        "-npL --exclusive-size -o - t",
        "-np --exclusive-size --output-attrs name,shsize -o - t",
    ];

    public TestContext TestContext { get; set; } = null!;

    /// <summary>The listing, the total, and the export with its <c>shsize</c>.</summary>
    /// <param name="disk">The disk the files are on.</param>
    [TestMethod]
    [DataRow("xfs")]
    [DataRow("btrfs")]
    [DataRow(Temporary)]
    public async Task ExclusiveSize_SharedExtents_MatchesGdu(string disk)
    {
        string gdu = FindGdu() ?? throw new AssertInconclusiveException(
            $"gdu is not installed: set {UpstreamEnvironment.VariableName("gdu")} with Set-DifferentialEnvironment.ps1.");
        using ClonedTree tree = await WriteTreeAsync(disk);
        StringBuilder differences = new();
        foreach (string commandLine in CommandLines)
        {
            string[] arguments = commandLine.Split(' ');
            string difference = ProcessResultComparer.DescribeDifferences(
                await RunDiskUsageAsync(gdu, arguments, tree.Root), await RunDiskUsageAsync(SnipExecutablePath, arguments, tree.Root));
            if (difference.Length > 0)
            {
                differences.Append(CultureInfo.InvariantCulture, $"gdu {commandLine}\n{difference}");
            }
        }

        Assert.AreEqual(string.Empty, differences.ToString(), await DescribeExtentsAsync(tree.Root));
    }

    /// <summary>The exclusive and shared KiB of each file: as expected, as <c>filefrag</c> reads them on Linux, and as each program exports them.</summary>
    /// <param name="disk">The disk the files are on.</param>
    [TestMethod]
    [DataRow("xfs")]
    [DataRow("btrfs")]
    [DataRow(Temporary)]
    public async Task ExclusiveSize_SharedExtents_IsWhatTheFileSystemSays(string disk)
    {
        using ClonedTree tree = await WriteTreeAsync(disk);
        SortedDictionary<string, string> expected = ExpectedUsages(tree);
        string[] paths = [.. expected.Keys];
        Dictionary<string, Dictionary<string, string>> answers = [];
        if (OperatingSystem.IsLinux())
        {
            answers["filefrag"] = await ReadExtentUsagesAsync(tree.Root, paths);
        }

        string[] arguments = ["-np", "--exclusive-size", "-o", "-", "t"];
        foreach (string program in new[] { FindGdu(), SnipExecutablePath }.OfType<string>())
        {
            ProcessResult result = await RunDiskUsageAsync(program, arguments, tree.Root);
            Assert.AreEqual(0, result.ExitCode, Encoding.UTF8.GetString(result.StandardError.Span));
            answers[Path.GetFileName(program)] = ReadExportedUsages(result.StandardOutput);
        }

        // One line a file, so that a failure shows every answer about it.
        Assert.AreEqual(
            string.Join('\n', expected.Select(usage => $"{usage.Key} {string.Join(' ', answers.Keys.Select(source => $"{source}:{usage.Value}"))}")),
            string.Join('\n', paths.Select(path => $"{path} {string.Join(' ', answers.Select(answer => $"{answer.Key}:{answer.Value.GetValueOrDefault(path, "not listed")}"))}")),
            $"exclusive+shared KiB\n{await DescribeExtentsAsync(tree.Root)}");
    }

    private static string SnipExecutablePath => Path.Combine(AppContext.BaseDirectory, "snip");

    private static string? FindGdu() => UpstreamEnvironment.Find("gdu", Environment.GetEnvironmentVariable);

    // btrfs keeps an extent whole as long as any file uses a part of it, so there the original of a changed clone still shares
    // all of it, which is all of the file because ClonedFiles.Write makes one extent. XFS counts the users of each block. For
    // APFS only what does not depend on this is expected.
    private static SortedDictionary<string, string> ExpectedUsages(ClonedTree tree)
    {
        SortedDictionary<string, string> usages = new(StringComparer.Ordinal)
        {
            ["alone/file"] = Usage(Whole, 0),
            ["whole/original"] = Usage(0, Whole),
            ["whole/clone"] = Usage(0, Whole),
            ["chain/original"] = Usage(0, Whole),
            ["chain/clone"] = Usage(0, Whole),
            ["chain/again"] = Usage(0, Whole),
            ["apart/one"] = Usage(0, Whole),
            ["apart/two"] = Usage(0, Whole),
            ["deleted/clone"] = Usage(Whole, 0),
            ["empty/original"] = Usage(0, 0),
            ["empty/clone"] = Usage(0, 0),
        };
        if (OperatingSystem.IsMacOS())
        {
            return usages;
        }

        foreach (string changed in ClonedTree.ChangedParts.Keys)
        {
            usages[$"{changed}/clone"] = Usage(Part, Whole - Part);
            usages[$"{changed}/original"] = tree.IsBtrfs ? Usage(0, Whole) : Usage(Part, Whole - Part);
        }

        usages["holes/original"] = usages["holes/clone"] = Usage(0, 2 * Part);
        if (tree.IsBtrfs)
        {
            usages[Compressed + "alone"] = Usage(Whole, 0);
            usages[Compressed + "original"] = usages[Compressed + "clone"] = Usage(0, Whole);
        }

        return usages;
    }

    private static string Usage(long exclusive, long shared) => string.Create(CultureInfo.InvariantCulture, $"{exclusive}+{shared}");

    private static string FindDirectory(string disk)
    {
        string? directory = Path.GetTempPath();
        if (disk != Temporary)
        {
            string variable = $"SNIP_TEST_{disk.ToUpperInvariant()}_DIRECTORY";
            directory = Environment.GetEnvironmentVariable(variable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Inconclusive($"{variable} names no directory on a {disk} disk.");
            }
        }

        return directory;
    }

    private async Task<ClonedTree> WriteTreeAsync(string disk)
    {
        ClonedTree tree = new(Path.Combine(FindDirectory(disk), $"snip-conformance-gdu-{Guid.NewGuid():N}"));
        try
        {
            if (ClonedFiles.FindWhyNot(tree.Root) is { } reason)
            {
                Assert.Inconclusive($"The {disk} disk cannot clone a file: {reason}");
            }

            tree.Write();
            if (tree.IsBtrfs)
            {
                await WriteCompressedAsync(tree.Root);
            }

            ClonedFiles.WriteEverythingToDisk();
            await WaitUntilDeletedExtentsAreFreeAsync(tree.Root);
            return tree;
        }
        catch
        {
            tree.Dispose();
            throw;
        }
    }

    // A file that is to be compressed is told so while it is empty.
    private async Task WriteCompressedAsync(string root)
    {
        string directory = Path.Combine(root, "t", "compressed");
        Directory.CreateDirectory(directory);
        foreach (string name in new[] { "alone", "original" })
        {
            string path = Path.Combine(directory, name);
            await File.WriteAllBytesAsync(path, [], TestContext.CancellationToken);
            await RunToolAsync("chattr", ["+c", path], root);
            ClonedFiles.Fill(path);
        }

        ClonedFiles.Clone(Path.Combine(directory, "original"), Path.Combine(directory, "clone"));
        StringAssert.Contains(
            await RunToolAsync("filefrag", ["-v", Path.Combine(directory, "original")], root), "encoded", "btrfs did not compress the file");
    }

    // XFS frees the extents of a deleted file in the background.
    private async Task WaitUntilDeletedExtentsAreFreeAsync(string root)
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        const string Survivor = "deleted/clone";
        long start = TimeProvider.System.GetTimestamp();
        while ((await ReadExtentUsagesAsync(root, [Survivor]))[Survivor] != Usage(Whole, 0) && TimeProvider.System.GetElapsedTime(start) < SettleTimeout)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(200), TestContext.CancellationToken);
        }
    }

    private async Task<Dictionary<string, string>> ReadExtentUsagesAsync(string root, IEnumerable<string> paths)
    {
        Dictionary<string, string> usages = [];
        foreach (string path in paths)
        {
            long exclusive = 0;
            long shared = 0;
            foreach (Match extent in ExtentLine().Matches(await RunToolAsync("filefrag", ["-b1024", "-v", Path.Combine("t", path)], root)))
            {
                long length = long.Parse(extent.Groups["length"].ValueSpan, CultureInfo.InvariantCulture);
                bool isShared = extent.Groups["flags"].ValueSpan.Contains("shared", StringComparison.Ordinal);
                exclusive += isShared ? 0 : length;
                shared += isShared ? length : 0;
            }

            usages[path] = Usage(exclusive, shared);
        }

        return usages;
    }

    private async Task<string> DescribeExtentsAsync(string root) => OperatingSystem.IsLinux()
        ? await RunToolAsync("filefrag", ["-b1024", "-v", .. Directory.EnumerateFiles(Path.Combine(root, "t"), "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal)], root)
        : string.Empty;

    private async Task<string> RunToolAsync(string program, string[] arguments, string directory)
    {
        ProcessResult result = await new ChildProcessRunner().RunAsync(new ProcessCommand(program, arguments, directory), TestContext.CancellationToken);
        Assert.AreEqual(0, result.ExitCode, $"{program}: {Encoding.UTF8.GetString(result.StandardError.Span)}");
        return Encoding.UTF8.GetString(result.StandardOutput.Span);
    }

    // The export's time of writing, which may differ by a second, is left out.
    private async Task<ProcessResult> RunDiskUsageAsync(string program, string[] arguments, string root)
    {
        string[] start = program == SnipExecutablePath ? ["disk"] : [];
        ProcessCommand command = new(program, [.. start, "--config-file", EmptyConfigFile, .. arguments], root);
        ProcessResult result = await new ChildProcessRunner().RunAsync(command, TestContext.CancellationToken);
        string output = TimeOfWriting().Replace(Encoding.Latin1.GetString(result.StandardOutput.Span), "\"timestamp\":0}", 1);
        return result with { StandardOutput = Encoding.Latin1.GetBytes(output) };
    }

    // An export is [major, minor, header, directory]; a directory is an array of itself and then its children, a file an object.
    private static Dictionary<string, string> ReadExportedUsages(ReadOnlyMemory<byte> export)
    {
        using JsonDocument document = JsonDocument.Parse(export);
        Dictionary<string, string> usages = [];
        AddUsages(document.RootElement[3], string.Empty, usages);
        return usages;
    }

    private static void AddUsages(JsonElement directory, string prefix, Dictionary<string, string> usages)
    {
        foreach (JsonElement child in directory.EnumerateArray().Skip(1))
        {
            if (child.ValueKind == JsonValueKind.Array)
            {
                AddUsages(child, $"{prefix}{child[0].GetProperty("name").GetString()}/", usages);
            }
            else
            {
                usages[prefix + child.GetProperty("name").GetString()] = Usage(KibibytesOf(child, "dsize"), KibibytesOf(child, "shsize"));
            }
        }
    }

    // An export leaves out a size of 0.
    private static long KibibytesOf(JsonElement file, string attribute) =>
        file.TryGetProperty(attribute, out JsonElement bytes) ? bytes.GetInt64() / 1024 : 0;

    // "   0:        0..    1023:      50176..     51199:   1024:             last,shared,eof"
    [GeneratedRegex(@"^\s*\d+:\s*\d+\.\.\s*\d+:\s*\d+\.\.\s*\d+:\s*(?<length>\d+):(?<flags>.*)$", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex ExtentLine();

    [GeneratedRegex("\"timestamp\":[0-9]+}", RegexOptions.CultureInvariant)]
    private static partial Regex TimeOfWriting();

    /// <summary>The files, each case in a folder of its own below <c>t</c>; <c>outside</c> is beside it. Deleted when disposed.</summary>
    private sealed class ClonedTree : IDisposable
    {
        /// <summary>The folders whose clone has a part changed, and where the part starts.</summary>
        public static readonly Dictionary<string, int> ChangedParts = new()
        {
            ["first"] = 0,
            ["middle"] = (ClonedFiles.FileLength - ClonedFiles.PartLength) / 2 / ClonedFiles.PartLength * ClonedFiles.PartLength,
            ["last"] = ClonedFiles.FileLength - ClonedFiles.PartLength,
        };

        public ClonedTree(string root)
        {
            Root = root;
            Directory.CreateDirectory(root);
            IsBtrfs = OperatingSystem.IsLinux() && new DriveInfo(root).DriveFormat == "btrfs";
        }

        public string Root { get; }

        public bool IsBtrfs { get; }

        public void Dispose() => Directory.Delete(Root, recursive: true);

        public void Write()
        {
            File.WriteAllBytes(Path.Combine(Root, EmptyConfigFile), []);
            Directory.CreateDirectory(Path.Combine(Root, "outside"));
            ClonedFiles.Write(In("alone/file"));
            WriteOriginalAndClone("whole");
            foreach ((string folder, int offset) in ChangedParts)
            {
                WriteOriginalAndClone(folder);
                ClonedFiles.Overwrite(In($"{folder}/clone"), offset);
            }

            WriteOriginalAndClone("chain");
            ClonedFiles.Clone(In("chain/clone"), In("chain/again"));

            ClonedFiles.Write(In("apart/one"));
            ClonedFiles.Clone(In("apart/one"), In("apart/two"));
            ClonedFiles.Clone(In("apart/one"), In("../outside/three"));

            WriteOriginalAndClone("deleted");
            File.Delete(In("deleted/original"));

            WriteOriginalAndClone("linked");
            ClonedFiles.HardLink(In("linked/clone"), In("linked/second-name"));

            ClonedFiles.WriteWithHole(In("holes/original"));
            ClonedFiles.Clone(In("holes/original"), In("holes/clone"));

            File.WriteAllBytes(In("empty/original"), []);
            ClonedFiles.Clone(In("empty/original"), In("empty/clone"));

            File.CreateSymbolicLink(In("followed/link"), "../../outside/three");
        }

        private void WriteOriginalAndClone(string folder)
        {
            ClonedFiles.Write(In($"{folder}/original"));
            ClonedFiles.Clone(In($"{folder}/original"), In($"{folder}/clone"));
        }

        // The path of a file below t, whose folder is made.
        private string In(string path)
        {
            string full = Path.GetFullPath(Path.Combine(Root, "t", path));
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            return full;
        }
    }
}
