using Snip.Ignore;
using Snip.Ripgrep.Options.FileTypes;
using Snip.Walk;

namespace Snip.Ripgrep.Selecting;

/// <summary>Pins how problems the shared walk finds are worded, for a machine where making a link needs no permission.</summary>
[TestClass]
public sealed class HaystackWalkTests : IDisposable
{
    private readonly RipgrepFixture fixture = new();
    private readonly StringWriter error = new();
    private readonly List<string> visited = [];

    public void Dispose()
    {
        error.Dispose();
        fixture.Dispose();
    }

    [TestMethod]
    public void VisitProblem_LinkLoop_NamesBothPaths()
    {
        IWalkVisitor walk = Walk(isImplicit: false, threads: 1);
        IWalkVisitor implicitWalk = Walk(isImplicit: true, threads: 1);
        WalkProblem loop = new(RipgrepFixture.Native("w/loop"), 1, WalkProblemKind.LinkLoop, null, "w");

        walk.VisitProblem(loop);
        implicitWalk.VisitProblem(loop);

        string path = RipgrepFixture.Native("w/loop");
        Assert.AreEqual($"rg: File system loop found: {path} points to an ancestor w\nrg: File system loop found: ./{path} points to an ancestor ./w\n", error.ToString());
    }

    [TestMethod]
    public void VisitProblem_BrokenLink_IsReportedUnlessARuleSkipsIt()
    {
        HaystackWalk walk = Walk(isImplicit: false, threads: 2, "!skipped");
        walk.Run(CancellationToken.None);

        walk.VisitProblem(Broken("docs/skipped", 1));
        walk.VisitProblem(Broken("docs/kept", 1));
        walk.VisitProblem(Broken("skipped", 0));

        Assert.AreEqual($"rg: {RipgrepFixture.Native("docs/kept")}: {RipgrepFixture.NotFound}\nrg: skipped: {RipgrepFixture.NotFound}\n", error.ToString());
    }

    [TestMethod]
    public void VisitProblem_UnreadableDirectory_IsReported()
    {
        Walk(isImplicit: true, threads: 1).VisitProblem(new WalkProblem("docs", 1, WalkProblemKind.Unreadable, new FileNotFoundException(), null));

        Assert.AreEqual($"rg: ./docs: IO error for operation on ./docs: {RipgrepFixture.NotFound}\n", error.ToString());
    }

    [TestMethod]
    public void VisitIgnoreFileError_IsNeverCalledByAWalkWithoutIgnoreRules()
    {
        IWalkVisitor walk = Walk(isImplicit: false, threads: 1);

        Assert.ThrowsExactly<NotSupportedException>(() => walk.VisitIgnoreFileError(new IgnoreFileError("x", 1, "x", new InvalidDataException())));
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(2)]
    public void Run_VisitorStops_VisitsNoOtherPath(int threads)
    {
        Walk(isImplicit: false, threads, paths: ["docs/readme.md", "-"], goesOn: false).Run(CancellationToken.None);

        CollectionAssert.AreEqual(new[] { "docs/readme.md" }, visited);
    }

    [TestMethod]
    [DataRow(true, 3)]
    [DataRow(false, 2)]
    public void Run_EmptyPath_HasThePlatformsErrorNumber(bool isWindows, int number)
    {
        fixture.Environment = fixture.Environment with { IsWindows = isWindows };

        Walk(isImplicit: false, threads: 2, paths: [string.Empty]).Run(CancellationToken.None);

        StringAssert.EndsWith(error.ToString(), $"(os error {number})\n");
    }

    [TestMethod]
    public void VisitEntry_HiddenAttribute_SkipsTheEntry()
    {
        HaystackWalk walk = Walk(isImplicit: false, threads: 1);
        walk.Run(CancellationToken.None);
        string path = RipgrepFixture.Native("docs/readme.md");

        WalkAction action = walk.VisitEntry(new WalkEntry(path, Path.Join(fixture.Root, path), "readme.md", 1, FileAttributes.Hidden, IsDirectory: false, IsLink: false));

        Assert.AreEqual(WalkAction.SkipContents, action);
    }

    private static WalkProblem Broken(string path, int depth) =>
        new(RipgrepFixture.Native(path), depth, WalkProblemKind.LinkNotFollowed, new FileNotFoundException(), null);

    private HaystackWalk Walk(bool isImplicit, int threads, string? glob = null, string[]? paths = null, bool goesOn = true)
    {
        RipgrepMessages messages = new(new RipgrepErrorWriter(error, isTerminal: false), true, true);
        WalkSettings settings = new(new SearchPaths(paths ?? ["docs"], isImplicit, IsOneFile: false), threads, false, null, false, false);
        EntryRules rules = new(new OverrideGlobs(glob is null ? [] : [glob], [], false, fixture.Root, isWindows: false), new FileTypeTable().Build(), includesHidden: false);
        WalkedIgnoreRules ignoreRules = new(new IgnoreOptions(), settings, fixture.Environment, new IgnoreErrorReport(messages, fixture.Environment.IsWindows), log: null);
        WalkedFileFilter filter = new(false, null, null, _ => default, _ => true, isWindows: true);
        return new HaystackWalk(settings, rules, ignoreRules, filter, fixture.Environment, messages, log: null, haystack =>
        {
            lock (visited)
            {
                visited.Add(haystack.Path);
            }

            return goesOn;
        });
    }
}
