namespace Snip.Gdu.Scanner;

/// <summary>Go's <c>filepath.EvalSymlinks</c>, on a real temporary directory; links are those of a fake, as Windows lets not every user make one.</summary>
[TestClass]
public sealed class EvaluatedLinkPathTests : IDisposable
{
    private static readonly char Separator = Path.DirectorySeparatorChar;

    private readonly string _directory = Directory.CreateTempSubdirectory("snip-gdu-evaluated-").FullName;

    // Windows may give the temporary directory by a short name.
    private string HeldDirectory => Evaluate(_directory)!;

    public EvaluatedLinkPathTests()
    {
        Directory.CreateDirectory(Path.Join(_directory, "Sub"));
        File.WriteAllText(Path.Join(_directory, "Sub", "File"), string.Empty);
        File.WriteAllText(Path.Join(_directory, "link"), string.Empty);
        File.WriteAllText(Path.Join(_directory, "loop"), string.Empty);
        File.WriteAllText(Path.Join(_directory, "broken"), string.Empty);
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [TestMethod]
    [DataRow("Sub/File", "Sub/File")]
    [DataRow("Sub/./../Sub//File", "Sub/File")]
    [DataRow("Sub/", "Sub")]
    [DataRow("link", "Sub/File")]
    [DataRow("broken", null)]
    [DataRow("loop", null)]
    [DataRow("none/../link", null)]
    [DataRow("Sub/File/", null)]
    public void Evaluate_Path_IsTheFileItLeadsToOrNull(string path, string? expected) =>
        Assert.AreEqual(expected is null ? null : Path.Join(HeldDirectory, expected.Replace('/', Separator)), Evaluate(Path.Join(_directory, path)));

    [TestMethod]
    [DataRow("", ".")]
    [DataRow(".", ".")]
    [DataRow("./.", ".")]
    [DataRow("./", ".")]
    [DataRow("..", "..")]
    [DataRow("../..", "../..")]
    public void Evaluate_RelativePath_StaysRelative(string path, string expected) =>
        Assert.AreEqual(expected.Replace('/', Separator), Evaluate(path));

    [TestMethod]
    public void Evaluate_OffWindows_KeepsTheNamesGiven()
    {
        string path = Path.Join(_directory, "GONE", "x");

        Assert.AreEqual(path, EvaluatedLinkPath.Evaluate(path, new LinkedFiles(_directory) { SeesEverything = true, IsWindows = false }));
    }

    [TestMethod]
    [DataRow(true, "")]
    [DataRow(true, "  ")]
    [DataRow(false, "")]
    public void GetEntry_NoName_IsNull(bool windows, string path) => Assert.IsNull(new SystemScanFileSystem(windows).GetEntry(path));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Evaluate_OnWindows_GivesEachNameAsItsDirectoryHoldsIt() =>
        Assert.AreEqual(Path.Join(HeldDirectory, "Sub", "File"), Evaluate(Path.Join(_directory, "SUB", "file")));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Evaluate_PathFromTheDirectoryOfADrive_IsNull() => Assert.IsNull(Evaluate("C:Sub"));

    // Seen by the fake, but not there for the listing that gives its name: as a directory that may not be listed.
    [TestMethod]
    public void Evaluate_DirectoryThatCannotBeListed_KeepsTheNameGiven()
    {
        string path = Path.Join(_directory, "GONE", "x");

        Assert.AreEqual(Path.Join(HeldDirectory, "GONE", "x"), EvaluatedLinkPath.Evaluate(path, new LinkedFiles(_directory) { SeesEverything = true, IsWindows = true }));
    }

    [TestMethod]
    [DataRow("/proc/self/fd/1", true)]
    [DataRow("/dev/other", false)]
    [DataRow("/proc/self", false)]
    [DataRow("/proc/self/fd/none", false)]
    public void LeadsToOpenFile_Path_IsTrueThroughALinkOfADescriptorDirectory(string path, bool expected) =>
        Assert.AreEqual(expected, EvaluatedLinkPath.LeadsToOpenFile(path, new LinkedFiles(_directory) { IsWindows = false }));

    [TestMethod]
    public void LeadsToOpenFile_OnWindows_IsFalse() =>
        Assert.IsFalse(EvaluatedLinkPath.LeadsToOpenFile("/proc/self/fd/1", new LinkedFiles(_directory) { IsWindows = true }));

    // An absolute link starts at the root of a drive on Windows, where nothing is called /proc.
    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void LeadsToOpenFile_StandardOutput_IsTrue() =>
        Assert.IsTrue(EvaluatedLinkPath.LeadsToOpenFile("/dev/stdout", new LinkedFiles(_directory)));

    private string? Evaluate(string path) => EvaluatedLinkPath.Evaluate(path, new LinkedFiles(_directory));

    private sealed class LinkedFiles(string directory) : IScanFileSystem
    {
        private readonly SystemScanFileSystem _disk = new();

        public bool SeesEverything { get; init; }

        public bool IsWindows { get; init; } = OperatingSystem.IsWindows();

        public char DirectorySeparator => _disk.DirectorySeparator;

        public string GetFullPath(string path) => _disk.GetFullPath(path);

        public ScanEntry? GetEntry(string fullPath) =>
            SeesEverything ? new ScanEntry("x", fullPath, ScanEntryKind.RegularFile, 0, 0, DateTimeOffset.UnixEpoch) : _disk.GetEntry(fullPath);

        public ScanEntry? GetLinkTarget(string fullPath) => _disk.GetLinkTarget(fullPath);

        public string? ReadLinkText(string fullPath) =>
            (fullPath.StartsWith(directory, StringComparison.Ordinal) ? Path.GetFileName(fullPath) : fullPath.Replace(Separator, '/')) switch
            {
                "link" => "Sub/File",
                "loop" => "loop",
                "broken" => "none",
                "/dev/stdout" => "/proc/self/fd/1",
                "/dev/other" => "stdin",
                "/proc/self" => "1234",
                "/proc/1234/fd/1" => "pipe:[77]",
                _ => null,
            };

        public IReadOnlyList<ScanEntry> ReadDirectory(string fullPath) => _disk.ReadDirectory(fullPath);

        public IReadOnlyList<string> GetMountPoints() => _disk.GetMountPoints();
    }
}
