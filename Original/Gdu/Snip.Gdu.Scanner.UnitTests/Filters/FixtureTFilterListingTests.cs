namespace Snip.Gdu.Scanner.Filters;

/// <summary>Each filter option on fixture t, against gdu 6.0.0's listing measured on 2026-12-17 at 12:30:12Z in a UTC-7 time zone (Gdu.md and BL-084's Notes); sizes in bytes.</summary>
[TestClass]
public sealed class FixtureTFilterListingTests
{
    private static readonly DateTimeOffset MeasuredNow = new(2026, 12, 17, 12, 30, 12, TimeSpan.Zero);
    private static readonly TimeZoneInfo MeasuredZone = TimeZoneInfo.CreateCustomTimeZone("UTC-7", TimeSpan.FromHours(-7), "UTC-7", "UTC-7");

    [TestMethod]
    public async Task NoHidden_LeavesOutTheHiddenDirectory()
    {
        (string listing, _) = await FixtureTListing.ScanAsync((_, _) => HiddenDirectoryFilter.Instance);

        Assert.AreEqual("6000 /a\n1 /c", listing);
    }

    [TestMethod]
    public async Task IgnoreDirs_AbsolutePath_LeavesOutThatDirectory()
    {
        (string listing, _) = await FixtureTListing.ScanAsync((_, root) => new IgnoredDirectoryPathsFilter([Path.Join(root, "a")], new SystemScanFileSystem()));

        Assert.AreEqual("300 /.h\n1 /c", listing);
    }

    [TestMethod]
    public async Task IgnoreDirsPattern_RelativePattern_MatchesThroughItsAbsoluteTwin()
    {
        (string listing, _) = await FixtureTListing.ScanAsync((directory, root) =>
            IgnoredDirectoryPatternFilter.Create(["t/a"], string.Empty, string.Empty, [root], new FixtureTRelativeFileSystem(directory))!);

        Assert.AreEqual("300 /.h\n1 /c", listing);
    }

    [TestMethod]
    public async Task IgnoreFrom_FileOfRegularExpressions_LeavesOutTheMatches()
    {
        (string listing, _) = await FixtureTListing.ScanAsync((directory, root) =>
            IgnoredDirectoryPatternFilter.Create([], WriteFile(directory, "xfile", ".*c"), string.Empty, [root], new SystemScanFileSystem())!);

        Assert.AreEqual("6000 /a\n300 /.h", listing);
    }

    [TestMethod]
    public async Task IgnoreFromGitignore_Name_LeavesOutThatNameAnywhere()
    {
        (string listing, _) = await FixtureTListing.ScanAsync((directory, root) =>
            IgnoredDirectoryPatternFilter.Create([], string.Empty, WriteFile(directory, "gfile", ".h\n"), [root], new SystemScanFileSystem())!);

        Assert.AreEqual("6000 /a\n1 /c", listing);
    }

    [TestMethod]
    public async Task IgnoreFromGitignore_RootedPattern_IsAnchoredAtTheScanRoot()
    {
        (string listing, _) = await FixtureTListing.ScanAsync((directory, root) =>
            IgnoredDirectoryPatternFilter.Create([], string.Empty, WriteFile(directory, "gfile", "/a\n"), [root], new SystemScanFileSystem())!);

        Assert.AreEqual("300 /.h\n1 /c", listing);
    }

    [TestMethod]
    public async Task Type_Json_CountsOnlyJsonFilesAndLeavesEmptiedDirectoriesTheirEntrySize()
    {
        (string listing, string files) = await FixtureTListing.ScanAsync((_, _) => new FileTypeFilter(["json"], []));

        Assert.AreEqual("5000 /a\n512 /c\n512 /.h", listing);
        Assert.AreEqual("two.json", files);
    }

    [TestMethod]
    public async Task Type_MixedCaseAndDots_MatchCaseInsensitively()
    {
        (string listing, _) = await FixtureTListing.ScanAsync((_, _) => new FileTypeFilter(["JSON", ".Txt"], []));

        Assert.AreEqual("6000 /a\n512 /c\n300 /.h", listing);
    }

    [TestMethod]
    public async Task ExcludeType_Txt_LeavesOutTextFiles()
    {
        (string listing, _) = await FixtureTListing.ScanAsync((_, _) => new FileTypeFilter([], ["txt"]));

        Assert.AreEqual("5000 /a\n512 /.h\n1 /c", listing);
    }

    [TestMethod]
    public async Task TypeAndExcludeType_TypeWins()
    {
        (string listing, _) = await FixtureTListing.ScanAsync((_, _) => new FileTypeFilter(["json"], ["json"]));

        Assert.AreEqual("5000 /a\n512 /c\n512 /.h", listing);
    }

    [TestMethod]
    public async Task MinSize_100_HidesTheDirectoryWithoutAFileOfAtLeast100Bytes()
    {
        (string listing, string files) = await FixtureTListing.ScanAsync((_, _) => new MinimumSizeFilter(100));

        Assert.AreEqual("6000 /a\n300 /.h", listing);
        Assert.AreEqual("h.txt one.txt two.json", files);
    }

    [TestMethod]
    public async Task MinSize_500_ListsOnlyTheDirectoryWithAFileOfAtLeast500Bytes()
    {
        (string listing, string files) = await FixtureTListing.ScanAsync((_, _) => new MinimumSizeFilter(500));

        Assert.AreEqual("6000 /a", listing);
        Assert.AreEqual("one.txt two.json", files);
    }

    [TestMethod]
    public async Task MinSize_1001_KeepsADirectoryWhoseOnlyKeptFileIsDeeper()
    {
        (string listing, string files) = await FixtureTListing.ScanAsync((_, _) => new MinimumSizeFilter(1001));

        Assert.AreEqual("5000 /a", listing);
        Assert.AreEqual("two.json", files);
    }

    [TestMethod]
    public async Task MaxAge_1Day_CountsADirectoryOfOnlyEmptiedDirectoriesAsEmpty()
    {
        (string listing, string files) = await FixtureTListing.ScanAsync((_, _) => TimeFilter(maxAge: "1d"));

        Assert.AreEqual("1024 /a\n512 /c\n512 /.h", listing);
        Assert.AreEqual(string.Empty, files);
    }

    [TestMethod]
    public async Task Until_Date_CountsADirectoryOfOnlyEmptiedDirectoriesAsEmpty()
    {
        (string listing, string files) = await FixtureTListing.ScanAsync((_, _) => TimeFilter(until: "2021-01-01"));

        Assert.AreEqual("1024 /a\n300 /.h\n1 /c", listing);
        Assert.AreEqual("h.txt x.yaml", files);
    }

    [TestMethod]
    public async Task Since_Date_KeepsFilesFromTheStartOfThatLocalDay()
    {
        (string listing, _) = await FixtureTListing.ScanAsync((_, _) => TimeFilter(since: "2021-01-02"));

        Assert.AreEqual("6000 /a\n512 /c\n512 /.h", listing);
    }

    [TestMethod]
    public async Task Until_Instant_KeepsFilesUpToAndIncludingIt()
    {
        (string listing, string files) = await FixtureTListing.ScanAsync((_, _) => TimeFilter(until: "2021-01-02T10:04:05Z"));

        Assert.AreEqual("1512 /a\n300 /.h\n1 /c", listing);
        Assert.AreEqual("h.txt one.txt x.yaml", files);
    }

    [TestMethod]
    public async Task MaxAge_1840Days_KeepsOnlyTheNewerFile()
    {
        (string listing, _) = await FixtureTListing.ScanAsync((_, _) => TimeFilter(maxAge: "1840d"));

        Assert.AreEqual("5000 /a\n512 /c\n512 /.h", listing);
    }

    [TestMethod]
    public async Task MinAge_1840Days_LeavesOutTheNewerFile()
    {
        (string listing, _) = await FixtureTListing.ScanAsync((_, _) => TimeFilter(minAge: "1840d"));

        Assert.AreEqual("1512 /a\n300 /.h\n1 /c", listing);
    }

    [TestMethod]
    public async Task AllOf_NoHiddenAndExcludeType_AppliesBoth()
    {
        (string listing, _) = await FixtureTListing.ScanAsync((_, _) => new AllOfScanFilter([HiddenDirectoryFilter.Instance, new FileTypeFilter([], ["txt"])]));

        Assert.AreEqual("5000 /a\n1 /c", listing);
    }

    private static FileTimeFilter TimeFilter(string since = "", string until = "", string maxAge = "", string minAge = "") =>
        FileTimeFilter.Create(since, until, maxAge, minAge, MeasuredNow, MeasuredZone);

    private static string WriteFile(string directory, string name, string content)
    {
        string path = Path.Join(directory, name);
        File.WriteAllText(path, content);
        return path;
    }
}
