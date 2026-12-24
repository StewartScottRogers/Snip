using Snip.Command.Abstractions;
using Snip.Gdu.Scanner;
using Snip.Gdu.Storage;
using Snip.SideEffects;

namespace Snip.Gdu;

/// <summary>
/// <c>snip disk --db</c> and <c>--read-from-storage</c> in the terminal UI on real files: <c>root/a/one</c> (3000 bytes), <c>root/big</c>
/// (9000), <c>root/c</c> (10) and, beside the root, <c>out/one</c>, which nothing may ever touch.
/// </summary>
[TestClass]
public sealed class GduStoredTuiTests : IDisposable
{
    private static readonly DateTime Written = new(2024, 5, 6, 7, 8, 9, DateTimeKind.Utc);

    private readonly TemporaryDirectory _directory = new();
    private GduTestMachine _machine = new() { OutputIsTerminal = true };

    public GduStoredTuiTests()
    {
        Write("root/a/one", 3000);
        Write("root/big", 9000);
        Write("root/c", 10);
        Write("out/one", 3000);
    }

    private string DatabasePath => PathOf("x.sqlite");

    public void Dispose() => _directory.Dispose();

    [TestMethod]
    public void Run_ScanStoredFromTheUi_IsBrowsedBackThoughTheDiskChanged()
    {
        Show("--db", DatabasePath, PathOf("root"));
        Write("root/new", 5);

        string stored = Show("--db", DatabasePath, "-r", PathOf("root"));

        Assert.Contains("big", stored);
        Assert.DoesNotContain("new", stored);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Run_ItemDeletedInTheUi_IsGoneFromTheNextListingWithItsSizeTakenOff(bool isRead)
    {
        Store();
        Assert.AreEqual((12010L, "a big c"), Stored());

        Delete("big", isRead);

        Assert.IsFalse(Path.Exists(PathOf("root/big")));
        Assert.AreEqual((3010L, "a c"), Stored());
        Assert.DoesNotContain("big", Show("--db", DatabasePath, "-r", PathOf("root")));
    }

    [TestMethod]
    public void Run_FileReplacedByADirectorySinceItWasStored_IsNotDeleted()
    {
        Store();
        File.Delete(PathOf("root/big"));
        Write("root/big/precious", 5);

        AssertRefusedUntouched("big");

        Assert.IsTrue(File.Exists(PathOf("root/big/precious")));
    }

    [TestMethod]
    public void Run_DirectoryReplacedByALinkSinceItWasStored_LeavesTheLinkAndWhatItLeadsTo()
    {
        Store();
        Directory.Delete(PathOf("root/a"), recursive: true);
        Directory.CreateSymbolicLink(PathOf("root/a"), PathOf("out"));

        AssertRefusedUntouched("a");

        Assert.IsTrue(Path.Exists(PathOf("root/a")));
    }

    /// <summary>What the root leads to by now is even alike in every name, size and time.</summary>
    [TestMethod]
    public void Run_RootReplacedByALinkSinceItWasStored_DeletesNothingBehindIt()
    {
        Store();
        Directory.Move(PathOf("root"), PathOf("moved"));
        Directory.CreateSymbolicLink(PathOf("root"), PathOf("moved"));

        AssertRefusedUntouched("big");

        Assert.IsTrue(File.Exists(PathOf("moved/big")));
    }

    [TestMethod]
    public void Run_DatabaseOfAnotherRoot_IsAnErrorBeforeTheUi()
    {
        Store();
        byte[] before = File.ReadAllBytes(DatabasePath);

        _machine = new GduTestMachine { OutputIsTerminal = true };
        (int exitCode, _, string error) = Run("--db", DatabasePath, "-r", PathOf("out"));

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual($"Error: reading stored analysis: the database holds no analysis of {PathOf("out")}, it holds the analysis of {PathOf("root")}\n", error);
        Assert.AreEqual(string.Empty, _machine.Terminal.Written);
        AssertUntouched(before);
    }

    /// <summary>A database made to delete outside its root: the names are those of its only item, or of the directory above it.</summary>
    [TestMethod]
    [DataRow("..", null)]
    [DataRow("../out/one", null)]
    [DataRow("../out", "one")]
    [DataRow("..", "out")]
    [DataRow("/", null)]
    public void Run_DatabaseWithNamesThatLeadOutOfItsRoot_DeletesNothing(string name, string? nameBelow)
    {
        StoreHostile(name, nameBelow, '/');

        AssertHostileRefused("d", nameBelow is not null);
        AssertHostileRefused("e", nameBelow is not null);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow(@"..\out\one", null)]
    [DataRow(@"..\out", "one")]
    [DataRow("a::$INDEX_ALLOCATION", null)]
    [DataRow("big::$DATA", null)]
    [DataRow("big.", null)]
    public void Run_DatabaseWithNamesWindowsTakesForOthers_DeletesNothing(string name, string? nameBelow)
    {
        StoreHostile(name, nameBelow, '\\');

        // The last two are asked about first: only the look at the disk refuses them.
        string answer = name.StartsWith("big", StringComparison.Ordinal) ? "l\r" : string.Empty;
        AssertHostileRefused("d" + answer, nameBelow is not null);
        AssertHostileRefused("e" + answer, nameBelow is not null);
    }

    [TestMethod]
    public void Run_DamagedDatabase_IsAnErrorBeforeTheUi()
    {
        Store();
        byte[] damaged = File.ReadAllBytes(DatabasePath);
        damaged.AsSpan(damaged.Length / 2).Fill(0xFF);
        File.WriteAllBytes(DatabasePath, damaged);

        _machine = new GduTestMachine { OutputIsTerminal = true };
        (int exitCode, _, string error) = Run("--db", DatabasePath, "-r", PathOf("root"));

        Assert.AreEqual(1, exitCode);
        Assert.StartsWith("Error: ", error);
        Assert.AreEqual(string.Empty, _machine.Terminal.Written);
        AssertUntouched(damaged);
    }

    [TestMethod]
    public void Run_SideEffectsRefusedAsTheKeysAreTyped_LeavesTheDiskAndTheDatabase()
    {
        Store();
        SideEffectRefusalScope? refusing = null;

        AssertRefusedUntouched("big", beforeKeys: () => refusing ??= SideEffectGate.StartRefusing());

        refusing!.Dispose();
    }

    private void Store() => Show("--db", DatabasePath, PathOf("root"));

    // A scan of a disk whose root holds nothing but one item, or one directory with one item.
    private void StoreHostile(string name, string? nameBelow, char separator)
    {
        _machine = new GduTestMachine();
        GduCommand command = new(_machine.Environment() with { ScanFiles = new HostileDisk(PathOf("root"), name, nameBelow, separator) });
        Assert.AreEqual(0, command.Run(new SnipInvocation(["-np", "--db", DatabasePath, PathOf("root")], TextReader.Null, TextWriter.Null, TextWriter.Null, CancellationToken.None)));
    }

    private void Delete(string name, bool isRead)
    {
        _machine = new GduTestMachine { OutputIsTerminal = true };
        _machine.Terminal.Keys = KeysTo(name) + "dl\rq\r";
        string[] options = isRead ? ["-r"] : [];
        Assert.AreEqual(0, Run(["--db", DatabasePath, .. options, PathOf("root")]).ExitCode);
    }

    // Tries to delete from the stored listing: an error is shown, and neither the files nor the database change.
    private void AssertRefusedUntouched(string name, Action? beforeKeys = null) => AssertRefusedUntouched(KeysTo(name) + "dl\r", isBelow: false, beforeKeys);

    private void AssertHostileRefused(string keys, bool isBelow) => AssertRefusedUntouched(keys, isBelow, beforeKeys: null);

    private void AssertRefusedUntouched(string keys, bool isBelow, Action? beforeKeys)
    {
        byte[] before = File.ReadAllBytes(DatabasePath);
        string files = FilesLeft();
        _machine = new GduTestMachine { OutputIsTerminal = true };
        _machine.Terminal.Keys = isBelow ? "l" : keys;
        _machine.Terminal.BeforeKeys = beforeKeys ?? (() => { });
        if (isBelow)
        {
            _machine.Terminal.LaterSteps.Enqueue(("/..", "j" + keys));
        }

        _machine.Terminal.LaterSteps.Enqueue(("Can't", "\rq"));

        Assert.AreEqual(0, Run("--db", DatabasePath, "-r", PathOf("root")).ExitCode);

        Assert.Contains("Can't", _machine.Terminal.Written);
        Assert.AreEqual(files, FilesLeft());
        AssertUntouched(before);
    }

    private void AssertUntouched(byte[] database)
    {
        Assert.AreSequenceEqual(database, File.ReadAllBytes(DatabasePath));
        Assert.AreEqual(3000, new FileInfo(PathOf("out/one")).Length);
    }

    // The rows are big, a, c.
    private static string KeysTo(string name) => name == "a" ? "j" : string.Empty;

    private (long Size, string Names) Stored()
    {
        DiskDirectory root = (DiskDirectory)new ScanDatabase(DatabasePath, OperatingSystem.IsWindows(), Path.DirectorySeparatorChar).Load(PathOf("root")).Root!;
        return (root.ApparentSize, string.Join(' ', root.Children.Select(child => child.Name)));
    }

    private string Show(params string[] arguments)
    {
        _machine = new GduTestMachine { OutputIsTerminal = true };
        Assert.AreEqual(0, Run(arguments).ExitCode);
        return _machine.Terminal.Written;
    }

    private (int ExitCode, string Output, string Error) Run(params string[] arguments)
    {
        using CancellationTokenSource deadline = new(TimeSpan.FromSeconds(30));
        using StringWriter output = new();
        using StringWriter error = new();
        GduCommand command = new(_machine.Environment() with { ScanFiles = new SystemScanFileSystem() });
        int exitCode = command.Run(new SnipInvocation(arguments, TextReader.Null, output, error, deadline.Token));
        return (exitCode, output.ToString(), error.ToString());
    }

    private string FilesLeft()
    {
        EnumerationOptions withoutLinks = new() { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint };
        return string.Join('\n', Directory.EnumerateFiles(_directory.Path, "*", withoutLinks).Select(path => $"{path} {new FileInfo(path).Length}").Order(StringComparer.Ordinal));
    }

    private void Write(string name, int size)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathOf(name))!);
        File.WriteAllBytes(PathOf(name), new byte[size]);
        File.SetLastWriteTimeUtc(PathOf(name), Written);
    }

    private string PathOf(string name) => Path.GetFullPath(_directory[name]);

    /// <summary>A disk that lists names no disk would. A file on it has the size and time of <c>out/one</c>.</summary>
    private sealed class HostileDisk(string root, string name, string? nameBelow, char separator) : IScanFileSystem
    {
        public bool IsWindows => OperatingSystem.IsWindows();

        public char DirectorySeparator => separator;

        public string GetFullPath(string path) => path;

        public ScanEntry? GetEntry(string fullPath) => fullPath == root ? Entry(root, ScanEntryKind.Directory) : null;

        public ScanEntry? GetLinkTarget(string fullPath) => null;

        public IReadOnlyList<ScanEntry> ReadDirectory(string fullPath) => fullPath == root
            ? [Entry(name, nameBelow is null ? ScanEntryKind.RegularFile : ScanEntryKind.Directory)]
            : [Entry(nameBelow!, ScanEntryKind.RegularFile)];

        public IReadOnlyList<string> GetMountPoints() => [];

        private static ScanEntry Entry(string itemName, ScanEntryKind kind) => new(itemName, itemName, kind, 3000, 3000, Written);
    }
}
