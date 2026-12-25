using Snip.Ignore;

namespace Snip.Walk;

[TestClass]
public sealed class DirectoryWalkerTests
{
    private static readonly WalkOptions Ordered = new() { NameOrder = StringComparer.Ordinal };

    [TestMethod]
    public async Task WalkAsync_WithNameOrder_VisitsDepthFirstWithDirectoriesBeforeTheirContents()
    {
        RecordingVisitor visitor = await WalkAsync(Tree(), Ordered, ["s", "s/a/g", ""]);

        Assert.AreEqual("s s/a s/a/b s/a/b/h s/a/g s/f s/a/g  s s/a s/a/b s/a/b/h s/a/g s/f", visitor.Paths);
        Assert.IsEmpty(visitor.Problems);
    }

    [TestMethod]
    public async Task WalkAsync_InParallel_VisitsEveryEntryOnce()
    {
        FakeFileSystem files = new FakeFileSystem().Directory("/w").Directory("/w/s");
        foreach (int directory in Enumerable.Range(0, 20))
        {
            files.Directory($"/w/s/{directory}").File($"/w/s/{directory}/x").Directory($"/w/s/{directory}/y").File($"/w/s/{directory}/y/z");
        }

        RecordingVisitor visitor = await WalkAsync(files, new WalkOptions { ThreadCount = 4 }, ["s"]);

        Assert.HasCount(81, visitor.Entries);
        Assert.HasCount(81, visitor.Entries.Select(entry => entry.Path).Distinct());
    }

    [TestMethod]
    public async Task WalkAsync_Entry_CarriesItsPathsNameDepthAndAttributes()
    {
        RecordingVisitor visitor = await WalkAsync(Tree(), Ordered, ["s"]);

        Assert.AreEqual(
            new WalkEntry(Path.Join("s", "a", "g"), Path.GetFullPath("/w/s/a/g"), "g", 2, FileAttributes.Normal, IsDirectory: false, IsLink: false),
            visitor.Entries.Single(entry => entry.Name == "g"));
        Assert.IsTrue(visitor.Entries.Single(entry => entry.Name == "a").IsDirectory);
    }

    // Z: is the drive's current folder and Z:\ its root; the drive here is the one the tests run on.
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("Z:", @"Z:s\a\g")]
    [DataRow(@"Z:\", @"Z:\w\s\a\g")]
    [DataRow("Z:.", @"Z:.\s\a\g")]
    [DataRow("Z:..", @"Z:..\w\s\a\g")]
    [DataRow("Z:s", @"Z:s\a\g")]
    public async Task WalkAsync_RootOnADrive_ShowsPathsThatNameTheFileWalked(string root, string expected)
    {
        string fullPath = Path.GetFullPath("/w/s/a/g");
        string drive = fullPath[..1];

        RecordingVisitor visitor = await WalkAsync(Tree().Directory("/"), Ordered, [root.Replace("Z", drive, StringComparison.Ordinal)]);

        WalkEntry entry = visitor.Entries.Single(entry => entry.Name == "g");
        Assert.AreEqual(expected.Replace("Z", drive, StringComparison.Ordinal), entry.Path);
        Assert.AreEqual(fullPath, entry.FullPath);
    }

    [TestMethod]
    [DataRow(0, 0, "s")]
    [DataRow(0, 1, "s s/a s/f")]
    [DataRow(2, 2, "s/a/b s/a/g")]
    [DataRow(3, null, "s/a/b/h")]
    public async Task WalkAsync_DepthLimits_VisitOnlyEntriesBetweenThem(int minimum, int? maximum, string expected)
    {
        WalkOptions options = new() { MinimumDepth = minimum, MaximumDepth = maximum };

        RecordingVisitor parallel = await WalkAsync(Tree(), options, ["s"]);
        RecordingVisitor ordered = await WalkAsync(Tree(), options with { NameOrder = StringComparer.Ordinal }, ["s"]);

        Assert.AreEqual(expected, parallel.SortedPaths);
        Assert.AreEqual(expected, ordered.Paths);
    }

    [TestMethod]
    public async Task WalkAsync_UnlistableDirectory_IsVisitedThenReportedAndTheWalkGoesOn()
    {
        UnauthorizedAccessException failure = new("denied");

        RecordingVisitor visitor = await WalkAsync(Tree().Unlistable("/w/s/a", failure), Ordered, ["s"]);

        Assert.AreEqual("s s/a s/a/b s/a/b/h s/a/g s/f", visitor.Paths);
        Assert.AreEqual("s/a:1:Unreadable", visitor.ProblemSummary);
        Assert.AreSame(failure, visitor.Problems.Single().Exception);
    }

    [TestMethod]
    public async Task WalkAsync_UnlistableDirectoryAtTheDepthLimit_IsVisitedAndNotReported()
    {
        FakeFileSystem files = Tree().Directory("/w/s/empty").Unlistable("/w/s/empty", new IOException("denied"));
        WalkOptions options = new() { MaximumDepth = 1 };

        RecordingVisitor parallel = await WalkAsync(files, options, ["s"]);
        RecordingVisitor ordered = await WalkAsync(files, options with { NameOrder = StringComparer.Ordinal }, ["s"]);

        Assert.AreEqual("s s/a s/empty s/f", parallel.SortedPaths);
        Assert.AreEqual("s s/a s/empty s/f", ordered.Paths);
        Assert.IsEmpty(parallel.Problems);
        Assert.IsEmpty(ordered.Problems);
    }

    [TestMethod]
    public async Task WalkAsync_MissingRoot_IsReportedAndTheNextRootIsWalked()
    {
        RecordingVisitor visitor = await WalkAsync(Tree(), Ordered, ["gone", "s/f"]);

        Assert.AreEqual("s/f", visitor.Paths);
        Assert.AreEqual("gone:0:Unreadable", visitor.ProblemSummary);
    }

    [TestMethod]
    public async Task WalkAsync_LinksNotFollowed_VisitsThemAsLinksExceptTheRoot()
    {
        FakeFileSystem files = Tree().Link("/w/link", "/w/s").Link("/w/s/up", "/w/s").Link("/w/s/broken", "/w/gone");

        RecordingVisitor visitor = await WalkAsync(files, Ordered with { MaximumDepth = 1 }, ["link"]);

        Assert.AreEqual("link link/a link/broken link/f link/up", visitor.Paths);
        Assert.IsEmpty(visitor.Problems);
        WalkEntry root = visitor.Entries.First();
        WalkEntry up = visitor.Entries.Last();
        Assert.IsTrue(root.IsLink && root.IsDirectory);
        Assert.IsTrue(up.IsLink && !up.IsDirectory);
    }

    [TestMethod]
    public async Task WalkAsync_LinksFollowed_VisitsTheirTargetsAndReportsLoopsAndBrokenLinks()
    {
        FakeFileSystem files = Tree().Directory("/o").File("/o/p")
            .Link("/w/s/a/up", "/w/s").Link("/w/s/broken", "/w/gone").Link("/w/s/out", "/o").Link("/w/s/file", "/o/p");

        RecordingVisitor visitor = await WalkAsync(files, Ordered with { FollowLinks = true }, ["s"]);

        Assert.AreEqual("s s/a s/a/b s/a/b/h s/a/g s/f s/file s/out s/out/p", visitor.Paths);
        Assert.AreEqual("s/a/up:2:LinkLoop s/broken:1:LinkNotFollowed", visitor.ProblemSummary);
        WalkProblem loop = visitor.Problems.First();
        Assert.AreEqual("s", loop.LoopAncestorPath);
        Assert.IsNull(loop.Exception);
        Assert.AreEqual(FileAttributes.Normal, visitor.Entries.Single(entry => entry.Name == "file").Attributes);
    }

    [TestMethod]
    [DataRow("", false, "s/a/up:2:LinkLoop s/broken:1:LinkNotFollowed")]
    [DataRow("broken/", false, "s/a/up:2:LinkLoop s/broken:1:LinkNotFollowed")]
    [DataRow("broken\nup", false, "s/a/up:2:LinkLoop")]
    [DataRow("broken\nup", true, "s/.hidden:1:LinkNotFollowed s/a/up:2:LinkLoop s/broken:1:LinkNotFollowed")]
    public async Task WalkAsync_IgnoredLinksCannotBeFollowed_ReportsThemOnlyWhenAskedButAlwaysReportsLoops(string ignoreFile, bool reportIgnored, string expected)
    {
        FakeFileSystem files = Tree().Link("/w/s/a/up", "/w/s").Link("/w/s/broken", "/w/gone").Link("/w/s/.hidden", "/w/gone").File("/w/s/.ignore", ignoreFile);

        RecordingVisitor visitor = await WalkAsync(files, Ordered with { FollowLinks = true, ReportIgnoredLinksNotFollowed = reportIgnored }, ["s"]);

        Assert.AreEqual("s s/a s/a/b s/a/b/h s/a/g s/f", visitor.Paths);
        Assert.AreEqual(expected, visitor.ProblemSummary);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task WalkAsync_BrokenLinkAsRoot_IsReportedAndTheNextRootIsWalked(bool followLinks)
    {
        FakeFileSystem files = Tree().Link("/w/broken", "/w/gone").File("/w/.ignore", "broken");

        RecordingVisitor visitor = await WalkAsync(files, Ordered with { FollowLinks = followLinks }, ["broken", "s/f"]);

        Assert.AreEqual("s/f", visitor.Paths);
        Assert.AreEqual("broken:0:LinkNotFollowed", visitor.ProblemSummary);
    }

    [TestMethod]
    public async Task WalkAsync_ProblemsAboveTheMinimumDepth_AreStillReported()
    {
        FakeFileSystem files = Tree().Link("/w/s/a/up", "/w/s").Directory("/w/s/locked").Unlistable("/w/s/locked", new UnauthorizedAccessException("denied"));

        RecordingVisitor visitor = await WalkAsync(files, Ordered with { FollowLinks = true, MinimumDepth = 3 }, ["s"]);

        Assert.AreEqual("s/a/b/h", visitor.Paths);
        Assert.AreEqual("s/a/up:2:LinkLoop s/locked:1:Unreadable", visitor.ProblemSummary);
    }

    [TestMethod]
    public async Task WalkAsync_StayOnFileSystem_VisitsAnotherFileSystemsDirectoryButNotItsContents()
    {
        FakeFileSystem files = Tree().Directory("/w/s/mount", fileSystem: 2).File("/w/s/mount/x");

        RecordingVisitor across = await WalkAsync(files, Ordered, ["s"]);
        RecordingVisitor within = await WalkAsync(files, Ordered with { StayOnFileSystem = true }, ["s"]);

        Assert.AreEqual("s s/a s/a/b s/a/b/h s/a/g s/f s/mount s/mount/x", across.Paths);
        Assert.AreEqual("s s/a s/a/b s/a/b/h s/a/g s/f s/mount", within.Paths);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow(1)]
    public async Task WalkAsync_StayOnFileSystemAndADirectoryCannotBeIdentified_ReportsItAndStaysOut(int? maximumDepth)
    {
        RecordingVisitor visitor = await WalkAsync(Tree().Unfollowable("/w/s/a"), Ordered with { StayOnFileSystem = true, MaximumDepth = maximumDepth }, ["s"]);

        Assert.AreEqual("s s/a s/f", visitor.Paths);
        Assert.AreEqual("s/a:1:Unreadable", visitor.ProblemSummary);
    }

    [TestMethod]
    public async Task WalkAsync_IgnoreRules_SkipIgnoredAndHiddenEntriesAndReportBadLines()
    {
        FakeFileSystem files = Tree().File("/w/s/.ignore", "b/").File("/w/s/a/.ignore", "g\n{x").File("/w/s/hidden", attributes: FileAttributes.Hidden);

        RecordingVisitor skipping = await WalkAsync(files, Ordered, ["s"]);
        RecordingVisitor everything = await WalkAsync(files, Ordered with { Ignore = null }, ["s"]);
        RecordingVisitor withHidden = await WalkAsync(files, Ordered with { Ignore = new IgnoreOptions { IncludeHidden = true } }, ["s"]);

        Assert.AreEqual("s s/a s/f", skipping.Paths);
        Assert.AreEqual(2, skipping.IgnoreFileErrors.Single().LineNumber);
        Assert.AreEqual("s s/.ignore s/a s/a/.ignore s/a/b s/a/b/h s/a/g s/f s/hidden", everything.Paths);
        Assert.IsEmpty(everything.IgnoreFileErrors);
        Assert.AreEqual("s s/.ignore s/a s/a/.ignore s/f s/hidden", withHidden.Paths);
    }

    [TestMethod]
    public async Task WalkAsync_VisitorSkipsContents_StaysOutOfThatDirectoryOnly()
    {
        RecordingVisitor visitor = new(entry => entry.Name == "b" ? WalkAction.SkipContents : WalkAction.Continue);

        await new DirectoryWalker(Ordered, Tree(), Tree()).WalkAsync(["s"], Path.GetFullPath("/w"), visitor);

        Assert.AreEqual("s s/a s/a/b s/a/g s/f", visitor.Paths);
    }

    [TestMethod]
    public async Task WalkAsync_VisitorStopsAnOrderedWalk_VisitsNothingMore()
    {
        RecordingVisitor visitor = new(entry => entry.Name == "b" ? WalkAction.Stop : WalkAction.Continue);

        await new DirectoryWalker(Ordered, Tree(), Tree()).WalkAsync(["s"], Path.GetFullPath("/w"), visitor);

        Assert.AreEqual("s s/a s/a/b", visitor.Paths);
    }

    [TestMethod]
    public async Task WalkAsync_VisitorStopsAParallelWalk_LeavesTheQueuedDirectoriesUnlisted()
    {
        FakeFileSystem files = new FakeFileSystem().Directory("/w/s").Directory("/w/s/a").File("/w/s/a/x").File("/w/s/a/y").Directory("/w/s/b").File("/w/s/b/z");
        RecordingVisitor visitor = new(entry => entry.Name == "x" ? WalkAction.Stop : WalkAction.Continue);

        await new DirectoryWalker(new WalkOptions { ThreadCount = 1 }, files, files).WalkAsync(["s"], Path.GetFullPath("/w"), visitor);

        Assert.AreEqual("s s/a s/b s/a/x", visitor.Paths);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task WalkAsync_VisitorThrows_EndsTheWalkWithItsException(bool isOrdered)
    {
        RecordingVisitor visitor = new(entry => entry.Name == "a" ? throw new InvalidOperationException("visitor") : WalkAction.Continue);
        DirectoryWalker walker = new(isOrdered ? Ordered : new WalkOptions { ThreadCount = 2 }, Tree(), Tree());

        InvalidOperationException thrown = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => walker.WalkAsync(["s"], Path.GetFullPath("/w"), visitor));

        Assert.AreEqual("visitor", thrown.Message);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task WalkAsync_Cancelled_ThrowsAndVisitsNothingMore(bool isOrdered)
    {
        using CancellationTokenSource source = new();
        RecordingVisitor visitor = new(_ =>
        {
            source.Cancel();
            return WalkAction.Continue;
        });
        DirectoryWalker walker = new(isOrdered ? Ordered : new WalkOptions(), Tree(), Tree());

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(() => walker.WalkAsync(["s"], Path.GetFullPath("/w"), visitor, source.Token));

        Assert.AreEqual("s", visitor.Paths);
    }

    [TestMethod]
    public async Task WalkAsync_NoThreads_Throws()
    {
        DirectoryWalker walker = new(new WalkOptions { ThreadCount = 0 }, Tree(), Tree());

        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() => walker.WalkAsync(["s"], Path.GetFullPath("/w"), new RecordingVisitor()));
    }

    private static FakeFileSystem Tree() => new FakeFileSystem()
        .Directory("/w").Directory("/w/s").Directory("/w/s/a").Directory("/w/s/a/b").File("/w/s/a/b/h").File("/w/s/a/g").File("/w/s/f");

    private static async Task<RecordingVisitor> WalkAsync(FakeFileSystem files, WalkOptions options, string[] roots)
    {
        RecordingVisitor visitor = new();
        await new DirectoryWalker(options, files, files).WalkAsync(roots, Path.GetFullPath("/w"), visitor);
        return visitor;
    }
}
