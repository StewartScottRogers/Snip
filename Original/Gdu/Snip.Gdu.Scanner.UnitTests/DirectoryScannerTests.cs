namespace Snip.Gdu.Scanner;

[TestClass]
public sealed class DirectoryScannerTests
{
    private static readonly DateTimeOffset Later = InMemoryScanFileSystem.Epoch.AddDays(1);

    // snip disk --sequential ended with a stack overflow on 5,000 real directories inside each other, which gdu 6.0.0 lists.
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void ScanAsync_VeryDeepTree_NeedsNoStackForItsDepth(bool sequential)
    {
        const int Levels = 20000;
        ScanOutcome? outcome = null;
        DirectoryScanner scanner = new(new NestedDirectories(Levels), IncludeEverythingScanFilter.Instance, new ScanOptions { Sequential = sequential });
        Thread thread = new(() => outcome = scanner.ScanAsync(["/d"], CancellationToken.None).GetAwaiter().GetResult(), 256 * 1024);

        thread.Start();
        thread.Join();

        Assert.AreEqual(Levels, outcome!.Root!.ItemCount);
    }

    [TestMethod]
    public async Task ScanAsync_FixtureTOnDiskAsGduOnWindows_GivesGduMeasuredSizesItemsAndTimes()
    {
        string directory = FixtureT.Create();
        try
        {
            ScanOutcome outcome = await Scanner(new SystemScanFileSystem(windows: true), new ScanOptions()).ScanAsync([Path.Join(directory, "t")], CancellationToken.None);

            Assert.IsNull(outcome.Error);
            Assert.AreEqual(FixtureT.Expected(Path.Join(directory, "t"), directorySize: 0), ScanTreeText.Describe(outcome.Root!));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public async Task ScanAsync_FixtureTOnDiskAsGduOffWindows_CountsEachDirectoryInDiskUsageOnly()
    {
        string directory = FixtureT.Create();
        try
        {
            ScanOutcome outcome = await Scanner(new SystemScanFileSystem(windows: false), new ScanOptions { Sequential = true }).ScanAsync([Path.Join(directory, "t")], CancellationToken.None);

            DiskItem root = outcome.Root!;
            Assert.AreEqual(6301, root.ApparentSize);
            Assert.AreEqual((5 + 5) * SystemScanFileSystem.UnixBlockSize, root.DiskUsage);
            Assert.AreEqual(9, root.ItemCount);
            Assert.AreEqual(1641117845, root.ModificationTime.ToUnixTimeSeconds());
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public async Task ScanAsync_ParallelAndSequential_GiveTheSameTree()
    {
        InMemoryScanFileSystem disk = WideTree();

        ScanOutcome parallel = await Scanner(disk, new ScanOptions { MaxCores = 4 }).ScanAsync(["/r"], CancellationToken.None);
        ScanOutcome sequential = await Scanner(disk, new ScanOptions { Sequential = true }).ScanAsync(["/r"], CancellationToken.None);

        Assert.AreEqual(ScanTreeText.Describe(sequential.Root!), ScanTreeText.Describe(parallel.Root!));
        Assert.AreEqual(1 + 4 + (4 * 5), parallel.Root!.ItemCount);
    }

    [TestMethod]
    public async Task ScanAsync_FilesAndDirectories_ListsFilesFirstThenDirectoriesEachByName()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/o").AddDirectory("/o/z").AddDirectory("/o/a").AddFile("/o/y", 1).AddFile("/o/b", 1);

        ScanOutcome outcome = await Scanner(disk, new ScanOptions()).ScanAsync(["/o"], CancellationToken.None);

        Assert.AreEqual("b y a z", string.Join(' ', ((DiskDirectory)outcome.Root!).Children.Select(child => child.Name)));
        Assert.AreEqual(2 + (2 * DiskDirectory.EmptyDirectoryApparentSize), outcome.Root!.ApparentSize);
    }

    [TestMethod]
    public async Task ScanAsync_RelativeRoot_NamesTheRootByItsAbsolutePath()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/work").AddDirectory("/work/c").AddFile("/work/c/x.yaml", 1);

        ScanOutcome outcome = await Scanner(disk, new ScanOptions()).ScanAsync(["./c/../c/"], CancellationToken.None);

        Assert.AreEqual("/work/c", outcome.Root!.Name);
        Assert.AreEqual(2, outcome.Root.ItemCount);
    }

    [TestMethod]
    public async Task ScanAsync_FileRoot_IsTheTree()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddFile("/one.txt", 1000);

        ScanOutcome outcome = await Scanner(disk, new ScanOptions()).ScanAsync(["/one.txt"], CancellationToken.None);

        Assert.IsInstanceOfType<DiskFile>(outcome.Root);
        Assert.AreEqual(1000, outcome.Root.ApparentSize);
        Assert.IsEmpty(outcome.Warnings);
    }

    [TestMethod]
    public async Task ScanAsync_SeveralRoots_ScansEachUnderAVirtualTopAndAFileRootAsAnUnreadableDirectory()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/c", modified: Later).AddFile("/c/x.yaml", 1).AddFile("/one.txt", 1000)
            .MakeUnreadable("/one.txt", "The system cannot find the path specified.");

        ScanOutcome outcome = await Scanner(disk, new ScanOptions()).ScanAsync(["/c", "/one.txt", "/c"], CancellationToken.None);

        DiskDirectory top = (DiskDirectory)outcome.Root!;
        Assert.AreEqual(string.Empty, top.Name);
        Assert.AreEqual("/c /one.txt", string.Join(' ', top.Children.Select(child => child.Name)));
        Assert.AreEqual(513, top.ApparentSize);
        Assert.AreEqual(DiskItemFlag.ReadError, top.Children[1].Flag);
        Assert.AreEqual(Later, top.ModificationTime);
        Assert.AreEqual("gdu: cannot read directory '/one.txt': The system cannot find the path specified.", outcome.Warnings.Single());
    }

    [TestMethod]
    public async Task ScanAsync_PipeSocketOrDeviceRoot_IsAnUnreadableDirectory()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddPipeSocketOrDevice("/pipe");

        ScanOutcome outcome = await Scanner(disk, new ScanOptions()).ScanAsync(["/pipe"], CancellationToken.None);

        Assert.AreEqual($"!/pipe asize=512 dsize=0 items=1 mtime={InMemoryScanFileSystem.Epoch.ToUnixTimeSeconds()}", ScanTreeText.Describe(outcome.Root!));
        Assert.AreEqual("gdu: cannot read directory '/pipe': Not a directory", outcome.Warnings.Single());
    }

    // Measured with gdu 6.0.0: off Windows the file keeps the blocks it takes; Windows has no block count.
    [TestMethod]
    [DataRow(false, 2000L)]
    [DataRow(true, 0L)]
    public async Task ScanAsync_FileAmongSeveralRoots_Is512BytesAndKeepsItsBlocksOffWindows(bool windows, long diskUsage)
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem(windows).AddDirectory("/c").AddFile("/c/x.yaml", 1).AddFile("/one.txt", 1000)
            .MakeUnreadable("/one.txt", "not a directory");

        ScanOutcome outcome = await Scanner(disk, new ScanOptions()).ScanAsync(["/c", "/one.txt"], CancellationToken.None);

        DiskItem file = ((DiskDirectory)outcome.Root!).Children[1];
        Assert.AreEqual((512L, diskUsage), (file.ApparentSize, file.DiskUsage));
    }

    [TestMethod]
    public async Task ScanAsDirectoriesAsync_DirectoryRoot_GivesTheTreeScanAsyncGives()
    {
        InMemoryScanFileSystem disk = WideTree();

        ScanOutcome checkedFirst = await Scanner(disk, new ScanOptions()).ScanAsync(["/r"], CancellationToken.None);
        ScanOutcome asDirectories = await Scanner(disk, new ScanOptions()).ScanAsDirectoriesAsync(["/r"], CancellationToken.None);

        Assert.AreEqual(ScanTreeText.Describe(checkedFirst.Root!), ScanTreeText.Describe(asDirectories.Root!));
    }

    // As gdu's UI does when r is pressed in a directory that is gone (measured): nothing is an error.
    [TestMethod]
    public async Task ScanAsDirectoriesAsync_RootsThatAreGoneOrAFile_AreUnreadableDirectories()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddFile("/file", 1000, Later).MakeUnreadable("/file", "not a directory").MakeUnreadable("/gone", "no such file or directory");

        ScanOutcome gone = await Scanner(disk, new ScanOptions()).ScanAsDirectoriesAsync(["/gone"], CancellationToken.None);
        ScanOutcome file = await Scanner(disk, new ScanOptions()).ScanAsDirectoriesAsync(["/file"], CancellationToken.None);

        Assert.IsNull(gone.Error);
        Assert.AreEqual($"!/gone asize=512 dsize=0 items=1 mtime={DateTimeOffset.MinValue.ToUnixTimeSeconds()}", ScanTreeText.Describe(gone.Root!));
        Assert.AreEqual($"!/file asize=512 dsize=0 items=1 mtime={Later.ToUnixTimeSeconds()}", ScanTreeText.Describe(file.Root!));
        Assert.AreEqual("gdu: cannot read directory '/gone': No such file or directory", gone.Warnings.Single());
    }

    [TestMethod]
    public async Task ScanAsDirectoriesAsync_RootThatIsALink_ListsItsTargetUnderTheLinksPath()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/other").AddFile("/link/o.txt", 9000).AddLink("/link", "/other");

        ScanOutcome outcome = await Scanner(disk, new ScanOptions()).ScanAsDirectoriesAsync(["/link"], CancellationToken.None);

        DiskDirectory root = (DiskDirectory)outcome.Root!;
        Assert.AreEqual("/link", root.FullPath);
        Assert.AreEqual("/link/o.txt", root.Children.Single().FullPath);
    }

    [TestMethod]
    public async Task ScanAsync_NestedRoots_FailsWithGdusMessage()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/t").AddDirectory("/t/c");

        ScanOutcome outcome = await Scanner(disk, new ScanOptions()).ScanAsync(["/t/c", "/t"], CancellationToken.None);

        Assert.IsNull(outcome.Root);
        Assert.AreEqual("directory /t/c is nested in /t, scanning both would count it twice", outcome.Error);
    }

    [TestMethod]
    public async Task ScanAsync_UnreadableDirectoryBelow_WarnsAndFlagsItsAncestors()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/r").AddDirectory("/r/a").AddDirectory("/r/a/locked").AddDirectory("/r/b")
            .MakeUnreadable("/r/a/locked", "permission denied");

        ScanOutcome outcome = await Scanner(disk, new ScanOptions()).ScanAsync(["/r"], CancellationToken.None);

        DiskDirectory root = (DiskDirectory)outcome.Root!;
        Assert.AreEqual(DiskItemFlag.ErrorBelow, root.Flag);
        Assert.AreEqual(DiskItemFlag.ErrorBelow, root.Children[0].Flag);
        Assert.AreEqual(DiskItemFlag.Empty, root.Children[1].Flag);
        Assert.AreEqual("gdu: cannot read directory '/r/a/locked': Permission denied", outcome.Warnings.Single());
    }

    // Measured with gdu 6.0.0 on a Linux directory that may be listed but not searched.
    [TestMethod]
    public async Task ScanAsync_FileTheSystemWillNotDescribe_WarnsAndFlagsItsDirectoryButKeepsTheRest()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/r").AddFile("/r/ok", 5).AddFile("/r/file", 7)
            .RefuseStatus("/r/file", "permission denied");

        ScanOutcome outcome = await Scanner(disk, new ScanOptions()).ScanAsync(["/r"], CancellationToken.None);

        DiskDirectory root = (DiskDirectory)outcome.Root!;
        Assert.AreEqual("ok", root.Children.Single().Name);
        Assert.AreEqual((DiskItemFlag.ReadError, 5L), (root.Flag, root.ApparentSize));
        Assert.AreEqual("gdu: cannot access '/r/file': Permission denied", outcome.Warnings.Single());
    }

    // As gdu's source has it: what was read before the failure counts.
    [TestMethod]
    public async Task ScanAsync_DirectoryThatFailsOnTheWay_KeepsWhatWasRead()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/r").AddDirectory("/r/half").AddFile("/r/half/read", 5)
            .MakeUnreadable("/r/half", "input/output error");

        ScanOutcome outcome = await Scanner(disk, new ScanOptions()).ScanAsync(["/r"], CancellationToken.None);

        DiskDirectory half = (DiskDirectory)((DiskDirectory)outcome.Root!).Children.Single();
        Assert.AreEqual((DiskItemFlag.ReadError, "read", 5L), (half.Flag, half.Children.Single().Name, outcome.Root!.ApparentSize));
        Assert.AreEqual("gdu: cannot read directory '/r/half': Input/output error", outcome.Warnings.Single());
    }

    [TestMethod]
    public async Task ScanAsync_NamesOutsideUtf8_AreKeptInTheOrderOfTheirBytes()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/r");
        foreach (string name in new[] { "x\uDCFF", "x\uFFFD", "x\u00E9", "x\uDC80" })
        {
            disk.AddFile("/r/" + name, 1);
        }

        ScanOutcome outcome = await Scanner(disk, new ScanOptions()).ScanAsync(["/r"], CancellationToken.None);

        CollectionAssert.AreEqual(new[] { "x\uDC80", "x\u00E9", "x\uFFFD", "x\uDCFF" }, ((DiskDirectory)outcome.Root!).Children.Select(child => child.Name).ToArray());
    }

    [TestMethod]
    public async Task ScanAsync_DirectoryWithNoEntries_FlagsItEmpty()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/w").AddDirectory("/w/e").AddDirectory("/w/f").AddDirectory("/w/f/inner")
            .AddDirectory("/w/many").AddFile("/w/many/z", 0);

        ScanOutcome outcome = await Scanner(disk, new ScanOptions()).ScanAsync(["/w"], CancellationToken.None);

        DiskDirectory root = (DiskDirectory)outcome.Root!;
        Assert.AreEqual("e f many", string.Join(' ', root.Children.Select(child => child.Name)));
        Assert.AreEqual(DiskItemFlag.Empty, root.Children[0].Flag);
        Assert.AreEqual(DiskItemFlag.None, root.Children[1].Flag);
        Assert.AreEqual(DiskItemFlag.Empty, ((DiskDirectory)root.Children[1]).Children[0].Flag);
        Assert.AreEqual(DiskItemFlag.None, root.Children[2].Flag);
        Assert.AreEqual(DiskItemFlag.None, root.Flag);
    }

    [TestMethod]
    public async Task ScanAsync_EmptyDirectoryRoot_FlagsTheRootEmpty()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/e");

        ScanOutcome outcome = await Scanner(disk, new ScanOptions()).ScanAsync(["/e"], CancellationToken.None);

        Assert.AreEqual(DiskItemFlag.Empty, outcome.Root!.Flag);
    }

    [TestMethod]
    public async Task ScanAsync_EveryEntryFilteredOut_LeavesTheDirectoryUnflagged()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/w").AddDirectory("/w/many").AddFile("/w/many/z.txt", 0);

        ScanOutcome outcome = await new DirectoryScanner(disk, new JsonOnlyNoHiddenFilter(), new ScanOptions()).ScanAsync(["/w"], CancellationToken.None);

        DiskDirectory many = (DiskDirectory)((DiskDirectory)outcome.Root!).Children[0];
        Assert.IsEmpty(many.Children);
        Assert.AreEqual(DiskItemFlag.None, many.Flag);
    }

    [TestMethod]
    public async Task ScanAsync_UnreadableDirectory_FlagsItUnreadableNotEmpty()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/r").AddDirectory("/r/locked")
            .MakeUnreadable("/r/locked", "permission denied");

        ScanOutcome outcome = await Scanner(disk, new ScanOptions()).ScanAsync(["/r"], CancellationToken.None);

        Assert.AreEqual(DiskItemFlag.ReadError, ((DiskDirectory)outcome.Root!).Children[0].Flag);
    }

    [TestMethod]
    public async Task ScanAsync_Filter_LeavesOutWhatItExcludes()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/t").AddDirectory("/t/.h").AddFile("/t/.h/h.txt", 300).AddDirectory("/t/c").AddFile("/t/c/x.yaml", 1).AddFile("/t/two.json", 5000);

        ScanOutcome outcome = await new DirectoryScanner(disk, new JsonOnlyNoHiddenFilter(), new ScanOptions()).ScanAsync(["/t"], CancellationToken.None);

        DiskDirectory root = (DiskDirectory)outcome.Root!;
        Assert.AreEqual("two.json c", string.Join(' ', root.Children.Select(child => child.Name)));
        Assert.AreEqual(DiskDirectory.EmptyDirectoryApparentSize, root.Children[1].ApparentSize);
        Assert.AreEqual(5000 + DiskDirectory.EmptyDirectoryApparentSize, root.ApparentSize);
    }

    [TestMethod]
    public async Task ScanAsync_NoCross_LeavesOutFileSystemsMountedBelowARoot()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/r").AddDirectory("/r/mnt").AddFile("/r/mnt/big", 9000).AddFile("/r/small", 1);
        disk.MountPoints.AddRange(["/", "/r/mnt"]);

        ScanOutcome crossing = await Scanner(disk, new ScanOptions()).ScanAsync(["/r"], CancellationToken.None);
        ScanOutcome notCrossing = await Scanner(disk, new ScanOptions { NoCross = true }).ScanAsync(["/r"], CancellationToken.None);

        Assert.AreEqual(9001, crossing.Root!.ApparentSize);
        Assert.AreEqual(1, notCrossing.Root!.ApparentSize);
    }

    [TestMethod]
    [DataRow(false, 6)]
    [DataRow(true, 1)]
    public async Task ScanAsync_LeftOutMountPoints_AreNotScannedWithOrWithoutNoCross(bool noCross, long expected)
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/r").AddDirectory("/r/mnt").AddFile("/r/mnt/big", 9000)
            .AddDirectory("/r/bound").AddFile("/r/bound/f", 5).AddFile("/r/small", 1);
        disk.MountPoints.AddRange(["/", "/r/mnt", "/r/bound"]);

        ScanOutcome outcome = await Scanner(disk, new ScanOptions { NoCross = noCross, LeftOutMountPoints = ["/r/mnt"] }).ScanAsync(["/r"], CancellationToken.None);

        Assert.AreEqual(expected, outcome.Root!.ApparentSize);
    }

    [TestMethod]
    public async Task ScanAsync_FollowSymlinks_CountsALinkedFilesSizeButNotADirectorys()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/r").AddDirectory("/d").AddFile("/f", 7000)
            .AddLink("/r/tofile", "/f").AddLink("/r/todir", "/d");

        ScanOutcome plain = await Scanner(disk, new ScanOptions()).ScanAsync(["/r"], CancellationToken.None);
        ScanOutcome followed = await Scanner(disk, new ScanOptions { FollowSymlinks = true }).ScanAsync(["/r"], CancellationToken.None);

        Assert.AreEqual(2 + 2, plain.Root!.ApparentSize);
        Assert.AreEqual(7000 + 2, followed.Root!.ApparentSize);
        DiskItem tofile = ((DiskDirectory)followed.Root).Children.Single(child => child.Name == "tofile");
        Assert.AreEqual(DiskItemFlag.None, tofile.Flag);
        Assert.AreEqual(DiskItemFlag.NotRegular, ((DiskDirectory)plain.Root).Children[0].Flag);
    }

    /// <summary>Laid out as gdu 6.0.0 was measured on Linux: the lines are in path order, and each directory is one read with errors.</summary>
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task ScanAsync_FollowSymlinks_LeavesABrokenLinkOutAndReportsIt(bool sequential)
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/w").AddDirectory("/w/d").AddFile("/w/d/f", 300).AddLink("/w/d/bad", "nope")
            .AddDirectory("/w/d/sub").AddLink("/w/d/sub/lost", "gone").AddLink("/w/d/nd", "/w/d/f/x");

        ScanOutcome outcome = await Scanner(disk, new ScanOptions { FollowSymlinks = true, Sequential = sequential }).ScanAsync(["/w"], CancellationToken.None);

        DiskDirectory root = (DiskDirectory)outcome.Root!;
        DiskDirectory directory = (DiskDirectory)root.Children[0];
        Assert.AreEqual("f sub", string.Join(' ', directory.Children.Select(child => child.Name)));
        Assert.AreEqual(DiskItemFlag.ErrorBelow, root.Flag);
        Assert.AreEqual(DiskItemFlag.ReadError, directory.Flag);
        Assert.AreEqual(DiskItemFlag.ReadError, directory.Children[1].Flag);
        Assert.AreEqual(512, directory.Children[1].ApparentSize);
        Assert.AreEqual(
            "gdu: cannot access '/w/d/bad': No such file or directory|gdu: cannot access '/w/d/nd': Not a directory|gdu: cannot access '/w/d/sub/lost': No such file or directory",
            string.Join('|', outcome.Warnings));
    }

    [TestMethod]
    public async Task ScanAsync_FollowSymlinksOnWindows_WordsABrokenLinkAsWindowsDoes()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem(windows: true).AddDirectory("/work").AddDirectory("/r").AddLink("/r/broken", "nothere.txt").AddLink("/r/deep", "no/deeper");

        ScanOutcome outcome = await Scanner(disk, new ScanOptions { FollowSymlinks = true }).ScanAsync(["/r"], CancellationToken.None);

        Assert.AreEqual(
            "gdu: cannot access '/r/broken': The system cannot find the file specified.|gdu: cannot access '/r/deep': The system cannot find the path specified.",
            string.Join('|', outcome.Warnings));
    }

    [TestMethod]
    public async Task ScanAsync_FollowSymlinksBrokenLinkWhoseTextIsInTheWorkingDirectory_CountsWhatIsThere()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/work").AddFile("/work/nothere.txt", 77).AddDirectory("/work/folder")
            .AddDirectory("/r").AddLink("/r/broken", "nothere.txt").AddLink("/r/todir", "folder");

        ScanOutcome outcome = await Scanner(disk, new ScanOptions { FollowSymlinks = true }).ScanAsync(["/r"], CancellationToken.None);

        Assert.AreEqual("broken:77 todir:6", string.Join(' ', ((DiskDirectory)outcome.Root!).Children.Select(child => $"{child.Name}:{child.ApparentSize}")));
        Assert.IsEmpty(outcome.Warnings);
    }

    [TestMethod]
    public async Task ScanAsync_FollowSymlinksLinkWhoseTextIsGone_LooksAtItsOwnPath()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/r").AddFile("/r/l", 4, kind: ScanEntryKind.SymbolicLink);

        ScanOutcome outcome = await Scanner(disk, new ScanOptions { FollowSymlinks = true }).ScanAsync(["/r"], CancellationToken.None);

        Assert.AreEqual(4, outcome.Root!.ApparentSize);
    }

    [TestMethod]
    public async Task ScanAsync_FollowSymlinksBrokenLinkLeftOutByItsName_IsNotReported()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/r").AddLink("/r/a.log", "gone.log").AddLink("/r/b.txt", "gone.txt");
        Filters.AllOfScanFilter filter = new([new Filters.FileTypeFilter(["txt"], []), new Filters.MinimumSizeFilter(500)]);

        ScanOutcome outcome = await new DirectoryScanner(disk, filter, new ScanOptions { FollowSymlinks = true }).ScanAsync(["/r"], CancellationToken.None);

        Assert.AreEqual("gdu: cannot access '/r/b.txt': No such file or directory", outcome.Warnings.Single());
    }

    [TestMethod]
    public async Task ScanAsync_MinimumSizeWithABrokenLinkBelow_KeepsItsDirectory()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/r").AddDirectory("/r/z").AddLink("/r/z/deep", "x/y");

        ScanOutcome outcome = await new DirectoryScanner(disk, new Filters.MinimumSizeFilter(10), new ScanOptions { FollowSymlinks = true }).ScanAsync(["/r"], CancellationToken.None);

        Assert.AreEqual("z", ((DiskDirectory)outcome.Root!).Children.Single().Name);
    }

    [TestMethod]
    public void Constructor_NullArgument_Throws()
    {
        InMemoryScanFileSystem disk = new();

        Assert.ThrowsExactly<ArgumentNullException>(() => new DirectoryScanner(null!, IncludeEverythingScanFilter.Instance, new ScanOptions()));
        Assert.ThrowsExactly<ArgumentNullException>(() => new DirectoryScanner(disk, null!, new ScanOptions()));
        Assert.ThrowsExactly<ArgumentNullException>(() => new DirectoryScanner(disk, IncludeEverythingScanFilter.Instance, null!));
    }

    private static DirectoryScanner Scanner(IScanFileSystem disk, ScanOptions options) =>
        new(disk, IncludeEverythingScanFilter.Instance, options);

    private static InMemoryScanFileSystem WideTree()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/r");
        for (int branch = 0; branch < 4; branch++)
        {
            disk.AddDirectory($"/r/d{branch}", modified: InMemoryScanFileSystem.Epoch.AddHours(branch));
            for (int leaf = 0; leaf < 5; leaf++)
            {
                disk.AddFile($"/r/d{branch}/f{leaf}", (branch * 10) + leaf, InMemoryScanFileSystem.Epoch.AddMinutes(leaf));
            }
        }

        return disk;
    }

    [TestMethod]
    public async Task ScanAsync_MinimumSize_HidesDirectoriesWithoutAKeptFileButKeepsUnreadableOnesAndTheRoot()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/r").AddDirectory("/r/small").AddDirectory("/r/small/deeper")
            .AddDirectory("/r/locked").AddDirectory("/r/big").AddDirectory("/r/big/inner")
            .AddFile("/r/small/deeper/tiny", 1).AddFile("/r/big/inner/large", 900)
            .MakeUnreadable("/r/locked", "permission denied");

        ScanOutcome outcome = await new DirectoryScanner(disk, new Filters.MinimumSizeFilter(100), new ScanOptions { Sequential = true }).ScanAsync(["/r"], CancellationToken.None);

        DiskDirectory root = (DiskDirectory)outcome.Root!;
        Assert.AreEqual("big locked", string.Join(' ', root.Children.Select(child => child.Name)));
        Assert.AreEqual("inner", ((DiskDirectory)root.Children[0]).Children[0].Name);
    }

    [TestMethod]
    public async Task ScanAsync_MinimumSizeKeepsNothing_KeepsTheRootAlone()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/r").AddDirectory("/r/d").AddFile("/r/d/f", 1);

        ScanOutcome outcome = await new DirectoryScanner(disk, new Filters.MinimumSizeFilter(100), new ScanOptions()).ScanAsync(["/r"], CancellationToken.None);

        DiskDirectory root = (DiskDirectory)outcome.Root!;
        Assert.IsEmpty(root.Children);
        Assert.AreEqual(512, root.ApparentSize);
    }

    private sealed class JsonOnlyNoHiddenFilter : IScanFilter
    {
        public bool IncludesDirectory(ScanEntry directory) => !directory.Name.StartsWith('.');

        public bool IncludesFile(ScanEntry file) => file.Name.EndsWith(".json", StringComparison.Ordinal);
    }
}
