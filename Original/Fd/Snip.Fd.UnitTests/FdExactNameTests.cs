using Snip.Command.Abstractions;

namespace Snip.Fd;

/// <summary>
/// <c>snip find</c> on Windows, on files and folders whose names differ only by a dot or a space at their end, so that no filter
/// names a file for what its neighbour holds (ADR-0397). What it lists was measured on fd 10.5.2.
/// </summary>
[TestClass]
[OSCondition(OperatingSystems.Windows)]
public sealed class FdExactNameTests
{
    private static readonly DateTime Old = new(2001, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Young = new(2010, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private string root = string.Empty;

    private string Exact => @"\\?\" + root + @"\";

    [TestInitialize]
    public void CreateTree() => root = Directory.CreateTempSubdirectory("snip-fd-exact-").FullName;

    // Only behind \\?\ does each name delete its own file.
    [TestCleanup]
    public void DeleteTree() => Directory.Delete(@"\\?\" + root, recursive: true);

    [TestMethod]
    [DataRow("a.")]
    [DataRow("a ")]
    [DataRow("a. ")]
    [DataRow("a .")]
    public void Run_FileBesideItsNeighbour_IsJudgedByItsOwnLengthAndTime(string name)
    {
        Write("a", string.Empty, Old);
        Write(name, "four", Young);

        Assert.AreEqual("a", Found("-t", "e", "."));
        Assert.AreEqual("a", Found("--changed-before", "2005-01-01"));
        Assert.AreEqual(name, Found("--changed-within", "2005-01-01"));
        Assert.AreEqual("a", Found("-L", "-t", "e", "."));
        Assert.AreEqual("a", Found("-S", "0b"));
        Assert.AreEqual(name, Found("-S", "4b"));
    }

    [TestMethod]
    [DataRow("a.")]
    [DataRow("a ")]
    public void Run_EmptyFileBesideAFullNeighbour_IsTheOnlyEmptyOne(string name)
    {
        Write("a", "four", Young);
        Write(name, string.Empty, Old);

        Assert.AreEqual(name, Found("-t", "e", "."));
        Assert.AreEqual(name, Found("--changed-before", "2005-01-01"));
    }

    [TestMethod]
    [DataRow("e ")]
    [DataRow("e. ")]
    public void Run_FolderEndingInASpace_ListsItsOwnFiles(string name)
    {
        Write(@"e\one", "1", Old);
        Write(name + @"\two", "22", Young);

        Assert.AreEqual(name + @"\two", Found(string.Empty, name));
        Assert.AreEqual($@"{name}\|{name}\two|e\|e\one", Found("."));
        Assert.AreEqual(@"e\one", Found("-t", "f", "--changed-before", "2005-01-01"));
        Assert.AreEqual($@"{root}\e\one", Found("-a", string.Empty, name));
    }

    // fd lists d for a folder named d. (measured), so the paths it prints for d.'s files are d's.
    [TestMethod]
    public void Run_FolderEndingInADot_ListsItsNeighboursFilesAsFdDoes()
    {
        Write(@"d\one", "1", Old);
        Write(@"d.\two", "22", Young);

        Assert.AreEqual(@"d.\|d.\one|d\|d\one", Found("."));
        Assert.AreEqual(@"d.\one", Found(string.Empty, "d."));
        Assert.AreEqual($@"{Exact}d.\two", Found(string.Empty, Exact + "d."));
    }

    [TestMethod]
    public void Run_EmptyFolderBesideAFullNeighbour_IsEmpty()
    {
        Write(@"g\x", "1", Old);
        Directory.CreateDirectory(Exact + @"g \");

        Assert.AreEqual(@"g \", Found("-t", "e", "."));
    }

    [TestMethod]
    public void Run_ReservedDeviceNamesAndLongPaths_AreFiles()
    {
        string folder = new string('l', 120) + @"\" + new string('m', 120) + @"\n ";
        Write("NUL", string.Empty, Old);
        Write(folder + @"\far", "1", Young);
        Write(folder + @"\far.", string.Empty, Old);

        Assert.AreEqual($@"NUL|{folder}\far.", Found("-t", "e", "."));
        Assert.AreEqual($@"NUL|{folder}\far.", Found("--changed-before", "2005-01-01"));
    }

    [TestMethod]
    public void Run_FollowedLinkToAFileEndingInADot_IsJudgedByThatFile()
    {
        Write("a", string.Empty, Old);
        Write("a.", "four", Young);
        File.CreateSymbolicLink(Exact + "link", "a.");

        Assert.AreEqual("a", Found("-L", "-t", "e", "."));
        Assert.AreEqual("a", Found("-L", "--changed-before", "2005-01-01"));
        Assert.AreEqual("a.|link", Found("-L", "-S", "4b"));
    }

    [TestMethod]
    public void Run_FollowedLinkToNothingWhoseNameEndsInADot_IsAnErrorUnlessItsNeighbourIsALinkToo()
    {
        File.CreateSymbolicLink(Exact + "gone.", "nothing");

        Assert.AreEqual(string.Empty, Found("-L", "."));

        File.CreateSymbolicLink(Exact + "gone", "nothing");
        Assert.AreEqual("gone|gone.", Found("-L", "."));
    }

    private void Write(string name, string text, DateTime lastWriteTime)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Exact + name)! + @"\");
        File.WriteAllText(Exact + name, text);
        File.SetLastWriteTimeUtc(Exact + name, lastWriteTime);
    }

    /// <summary>What the search prints, in ordinal order and joined by <c>|</c>, which no name can hold.</summary>
    private string Found(params string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        FdSearch search = new(
            new Walk.DiskWalkFileSystem(listsAsRust: true), new Ignore.DiskIgnoreFileSystem(), NoGlobalIgnoreFiles.Create(), FdEntryInspector.ForCurrentPlatform, TimeProvider.System);

        int exitCode = new FdCommand(search, () => root).Run(new SnipInvocation(arguments, TextReader.Null, output, error, CancellationToken.None));

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, error.ToString());
        return string.Join('|', output.ToString().TrimEnd('\n').Split('\n').Order(StringComparer.Ordinal));
    }
}
