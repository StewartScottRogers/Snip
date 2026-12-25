namespace Snip.Gdu.Scanner.Filters;

[TestClass]
public sealed class HiddenDirectoryFilterTests
{
    [TestMethod]
    public void IncludesDirectory_DotName_IsLeftOutButFilesAreKept()
    {
        Assert.IsFalse(HiddenDirectoryFilter.Instance.IncludesDirectory(Entries.Directory(".git", "/r/.git")));
        Assert.IsTrue(HiddenDirectoryFilter.Instance.IncludesDirectory(Entries.Directory("git", "/r/git")));
        Assert.IsTrue(HiddenDirectoryFilter.Instance.IncludesFile(Entries.File(".hidden", 1)));
        Assert.ThrowsExactly<ArgumentNullException>(() => HiddenDirectoryFilter.Instance.IncludesDirectory(null!));
    }
}

[TestClass]
public sealed class MinimumSizeFilterTests
{
    [TestMethod]
    public void IncludesFile_BelowTheMinimum_IsLeftOut()
    {
        MinimumSizeFilter filter = new(500);

        Assert.IsFalse(filter.IncludesFile(Entries.File("a", 499)));
        Assert.IsTrue(filter.IncludesFile(Entries.File("a", 500)));
        Assert.IsTrue(filter.IncludesDirectory(Entries.Directory("d", "/d")));
        Assert.ThrowsExactly<ArgumentNullException>(() => filter.IncludesFile(null!));
    }
}

[TestClass]
public sealed class FileTypeFilterTests
{
    [TestMethod]
    [DataRow("Makefile", false, true)]
    [DataRow("x.", true, false)]
    [DataRow("a.b.JSON", false, false)]
    public void IncludesFile_Name_FollowsGosExtension(string name, bool includedByType, bool includedByExclusion)
    {
        Assert.AreEqual(includedByType, new FileTypeFilter([string.Empty], []).IncludesFile(Entries.File(name, 1)));
        Assert.AreEqual(includedByExclusion, new FileTypeFilter([], ["", "json"]).IncludesFile(Entries.File(name, 1)));
    }

    [TestMethod]
    public void Members_NullArgumentsAndDirectories_AreHandled()
    {
        Assert.IsTrue(new FileTypeFilter(["x"], []).IncludesDirectory(Entries.Directory("d", "/d")));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FileTypeFilter(null!, []));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FileTypeFilter([], null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FileTypeFilter([], []).IncludesFile(null!));
    }
}

[TestClass]
public sealed class IgnoredDirectoryPathsFilterTests
{
    // gdu goes on without the absolute spelling of such a path.
    [TestMethod]
    [DataRow(" ")]
    [DataRow("a\0b")]
    public void IncludesDirectory_IgnoredPathWithoutAnAbsoluteForm_IsMatchedOnlyAsGiven(string path)
    {
        IgnoredDirectoryPathsFilter filter = new([path], new SystemScanFileSystem(windows: true));

        Assert.IsFalse(filter.IncludesDirectory(Entries.Directory("d", path)));
        Assert.IsTrue(filter.IncludesDirectory(Entries.Directory("d", "/d")));
    }

    [TestMethod]
    public void IncludesDirectory_DefaultPathsOffWindows_LeavesOutBothSpellings()
    {
        IgnoredDirectoryPathsFilter filter = new(IgnoredDirectoryPathsFilter.DefaultPaths, new InMemoryScanFileSystem());

        Assert.IsFalse(filter.IncludesDirectory(Entries.Directory("proc", "/proc")));
        Assert.IsFalse(filter.IncludesDirectory(Entries.Directory("run", "run")));
        Assert.IsTrue(filter.IncludesDirectory(Entries.Directory("home", "/home")));
        Assert.IsTrue(filter.IncludesFile(Entries.File("proc", 1)));
    }

    [TestMethod]
    public void IncludesDirectory_RelativePath_MatchesItsAbsoluteTwin()
    {
        IgnoredDirectoryPathsFilter filter = new(["x"], new InMemoryScanFileSystem());

        Assert.IsFalse(filter.IncludesDirectory(Entries.Directory("x", "/work/x")));
    }

    [TestMethod]
    public void Constructor_NullArgument_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new IgnoredDirectoryPathsFilter(null!, new InMemoryScanFileSystem()));
        Assert.ThrowsExactly<ArgumentNullException>(() => new IgnoredDirectoryPathsFilter([], null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => new IgnoredDirectoryPathsFilter([], new InMemoryScanFileSystem()).IncludesDirectory(null!));
    }
}

[TestClass]
public sealed class GoPathTwinTests
{
    [TestMethod]
    [DataRow("/", false, ".")]
    [DataRow("/a/b/", false, "a/b")]
    [DataRow("a", false, "/work/a")]
    [DataRow(@"C:\a", true, null)]
    [DataRow(@"\\server\share", true, null)]
    [DataRow("/a", true, "/a")]
    [DataRow("C:", true, "/work/C:")]
    [DataRow(@"\a", true, @"/work/\a")]
    [DataRow(@"1:\a", true, @"/work/1:\a")]
    [DataRow(@"Ca\b", true, @"/work/Ca\b")]
    [DataRow("C:a", true, "/work/C:a")]
    [DataRow("a", true, "/work/a")]
    [DataRow(@"x\y", true, @"/work/x\y")]
    public void Of_Path_GivesGosOtherSpelling(string path, bool windows, string? expected)
    {
        Assert.AreEqual(expected, GoPathTwin.Of(path, new InMemoryScanFileSystem(windows)));
    }

    // Measured with gdu 6.0.0: such a pattern still matches as it is spelled.
    [TestMethod]
    [DataRow("a\0b")]
    [DataRow("/a\0b")]
    public void Of_PathThatCannotBeMadeAbsolute_IsNull(string path) => Assert.IsNull(GoPathTwin.Of(path, new SystemScanFileSystem(windows: false)));
}

[TestClass]
public sealed class AllOfScanFilterTests
{
    [TestMethod]
    public void Includes_EveryFilterMustKeep()
    {
        AllOfScanFilter filter = new([HiddenDirectoryFilter.Instance, new MinimumSizeFilter(2)]);

        Assert.IsFalse(filter.IncludesDirectory(Entries.Directory(".h", "/.h")));
        Assert.IsTrue(filter.IncludesDirectory(Entries.Directory("h", "/h")));
        Assert.IsFalse(filter.IncludesFile(Entries.File("f", 1)));
        Assert.IsTrue(filter.IncludesFile(Entries.File("f", 2)));
    }
}

[TestClass]
public sealed class IgnoreFileLinesTests
{
    [TestMethod]
    [DataRow(0, true, "open p: The system cannot find the file specified.")]
    [DataRow(1, true, "open p: The system cannot find the path specified.")]
    [DataRow(0, false, "open p: no such file or directory")]
    [DataRow(1, false, "open p: no such file or directory")]
    [DataRow(2, true, "open p: Access is denied.")]
    [DataRow(2, false, "open p: permission denied")]
    [DataRow(3, false, "open p: busy")]
    [DataRow(3, true, "open p: busy")]
    public void OpenFailure_Failure_GivesGosText(int kind, bool windows, string expected)
    {
        Exception failure = kind switch
        {
            0 => new FileNotFoundException(),
            1 => new DirectoryNotFoundException(),
            2 => new UnauthorizedAccessException(),
            _ => new IOException("busy"),
        };

        Assert.AreEqual(expected, IgnoreFileLines.OpenFailure("p", failure, windows));
    }

    [TestMethod]
    [DataRow(true, "Incorrect function.")]
    [DataRow(false, "is a directory")]
    public void Read_Directory_GivesGosReadError(bool windows, string reason)
    {
        string directory = Path.TrimEndingDirectorySeparator(Path.GetTempPath());

        ScanFilterException failure = Assert.ThrowsExactly<ScanFilterException>(() => IgnoreFileLines.Read(directory, windows).Any());

        Assert.AreEqual($"read {directory}: {reason}", failure.Message);
    }

    [TestMethod]
    public void Read_NullPath_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => IgnoreFileLines.Read(null!, windows: false));
        Assert.ThrowsExactly<ArgumentNullException>(() => IgnoreFileLines.OpenFailure("p", null!, windows: false));
    }
}

[TestClass]
public sealed class ScanFilterExceptionTests
{
    [TestMethod]
    public void Constructors_KeepMessageAndCause()
    {
        InvalidOperationException cause = new();

        Assert.IsNotNull(new ScanFilterException().Message);
        Assert.AreEqual("m", new ScanFilterException("m").Message);
        Assert.AreSame(cause, new ScanFilterException("m", cause).InnerException);
    }
}

[TestClass]
public sealed class IScanFilterTests
{
    [TestMethod]
    public void FiltersFiles_EachFilter_IsOnOnlyForGdusFileFilters()
    {
        DateTimeOffset now = DateTimeOffset.UnixEpoch;

        Assert.IsFalse(((IScanFilter)IncludeEverythingScanFilter.Instance).FiltersFiles);
        Assert.IsFalse(((IScanFilter)HiddenDirectoryFilter.Instance).FiltersFiles);
        Assert.IsTrue(new FileTypeFilter(["json"], []).FiltersFiles);
        Assert.IsTrue(new FileTypeFilter([], ["json"]).FiltersFiles);
        Assert.IsFalse(new FileTypeFilter([], []).FiltersFiles);
        Assert.IsFalse(FileTimeFilter.Create("", "", "", "", now, TimeZoneInfo.Utc).FiltersFiles);
        Assert.IsTrue(FileTimeFilter.Create("2021-01-01", "", "", "", now, TimeZoneInfo.Utc).FiltersFiles);
        Assert.IsTrue(FileTimeFilter.Create("", "2021-01-01", "", "", now, TimeZoneInfo.Utc).FiltersFiles);
        Assert.IsTrue(FileTimeFilter.Create("", "2021-01-01T00:00:00Z", "", "", now, TimeZoneInfo.Utc).FiltersFiles);
        Assert.IsTrue(new MinimumSizeFilter(1).FiltersFiles);
        Assert.IsFalse(new MinimumSizeFilter(0).FiltersFiles);
        Assert.IsTrue(new AllOfScanFilter([HiddenDirectoryFilter.Instance, new MinimumSizeFilter(1)]).FiltersFiles);
        Assert.IsFalse(new AllOfScanFilter([HiddenDirectoryFilter.Instance]).FiltersFiles);
    }

    [TestMethod]
    public void HidesDirectoriesWithoutFiles_EachFilter_IsOnOnlyForAMinimumSizeAbove0()
    {
        Assert.IsFalse(((IScanFilter)IncludeEverythingScanFilter.Instance).HidesDirectoriesWithoutFiles);
        Assert.IsFalse(((IScanFilter)new FileTypeFilter(["json"], [])).HidesDirectoriesWithoutFiles);
        Assert.IsTrue(new MinimumSizeFilter(1).HidesDirectoriesWithoutFiles);
        Assert.IsFalse(new MinimumSizeFilter(-1).HidesDirectoriesWithoutFiles);
        Assert.IsTrue(new AllOfScanFilter([HiddenDirectoryFilter.Instance, new MinimumSizeFilter(1)]).HidesDirectoriesWithoutFiles);
        Assert.IsFalse(new AllOfScanFilter([new FileTypeFilter(["json"], [])]).HidesDirectoriesWithoutFiles);
    }
}

internal static class Entries
{
    public static ScanEntry Directory(string name, string path) => new(name, path, ScanEntryKind.Directory, 0, 0, DateTimeOffset.UnixEpoch);

    public static ScanEntry File(string name, long size) => new(name, "/" + name, ScanEntryKind.RegularFile, size, size, DateTimeOffset.UnixEpoch);
}
