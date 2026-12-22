using System.Text;
using System.Threading.Channels;
using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Walker;
using Snip.Fzf.Source.Commands;
using Snip.Fzf.Source.Reading;

namespace Snip.Fzf.Source.Walking;

// Every listing was measured with the pinned fzf 0.76.0 on 2026-12-21, on the tree each test builds:
//   script -qec "fzf -f '' <arguments> > out" /dev/null
// on Linux (standard input is then a terminal, so fzf walks), and in a console of its own on Windows.
// fzf's order across directories differs from run to run, so listings are compared sorted.
[TestClass]
public sealed class FzfWalkerSourceTests
{
    private const string FilesAndDirectories = "--walker=file,dir,hidden";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("", ".dot a.txt b.txt broken filelink .hid/h dirlink/.k dirlink/m.cs x/src/deep/w z/r dirlink/deep/n.cs src/.k src/m.cs src/deep/n.cs")]
    [DataRow("--walker=file", ".dot a.txt b.txt broken filelink z/r x/src/deep/w src/.k src/m.cs src/deep/n.cs")]
    [DataRow("--walker=dir", "z/ empty/ x/ x/src/ x/src/deep/ src/ src/deep/ locked/")]
    [DataRow("--walker=file,dir", ".dot a.txt b.txt broken filelink empty/ z/ z/r x/ x/src/ x/src/deep/ x/src/deep/w locked/ src/ src/.k src/m.cs src/deep/ src/deep/n.cs")]
    [DataRow("--walker=file,follow", ".dot a.txt b.txt broken filelink dirlink/.k dirlink/m.cs dirlink/deep/n.cs x/src/deep/w z/r src/.k src/m.cs src/deep/n.cs")]
    [DataRow("--walker=dir,follow", "dirlink/ empty/ dirlink/up/ dirlink/deep/ z/ dirlink/deep/toSrc/ x/ x/src/ src/ x/src/deep/ src/up/ locked/ src/deep/ src/deep/toSrc/")]
    [DataRow("--walker=file,dir,follow", ".dot a.txt b.txt broken dirlink/ filelink empty/ locked/ dirlink/.k dirlink/m.cs dirlink/up/ dirlink/deep/ z/ x/ dirlink/deep/n.cs z/r x/src/ dirlink/deep/toSrc/ x/src/deep/ x/src/deep/w src/ src/.k src/m.cs src/up/ src/deep/ src/deep/n.cs src/deep/toSrc/")]
    [DataRow("--walker=file,hidden", ".dot a.txt b.txt broken filelink .hid/h src/.k src/m.cs z/r src/deep/n.cs x/src/deep/w")]
    [DataRow("--walker=dir,hidden", "z/ src/ empty/ src/deep/ .hid/ x/ x/src/ x/src/deep/ locked/")]
    [DataRow("--walker=file,dir,hidden", ".dot a.txt b.txt broken filelink locked/ x/ x/src/ x/src/deep/ x/src/deep/w .hid/ .hid/h empty/ z/ src/ z/r src/.k src/m.cs src/deep/ src/deep/n.cs")]
    [DataRow("--walker=file,follow,hidden", ".dot a.txt b.txt broken filelink z/r dirlink/.k dirlink/m.cs dirlink/deep/n.cs .hid/h src/.k src/m.cs src/deep/n.cs x/src/deep/w")]
    [DataRow("--walker=dir,follow,hidden", "dirlink/ z/ dirlink/up/ dirlink/deep/ locked/ dirlink/deep/toSrc/ x/ empty/ x/src/ src/ x/src/deep/ .hid/ src/up/ src/deep/ src/deep/toSrc/")]
    [DataRow("--walker=file,dir,follow,hidden", ".dot a.txt b.txt broken dirlink/ filelink empty/ .hid/ .hid/h x/ x/src/ x/src/deep/ x/src/deep/w z/ dirlink/.k dirlink/m.cs dirlink/up/ dirlink/deep/ dirlink/deep/n.cs z/r dirlink/deep/toSrc/ src/ src/.k src/m.cs locked/ src/up/ src/deep/ src/deep/n.cs src/deep/toSrc/")]
    public async Task RunAsync_WalkerFlags_ListsWhatFzfLists(string arguments, string expected) =>
        await AssertListsAsync(expected, MeasuredTree().System(), arguments);

    [TestMethod]
    [DataRow("src", ".dot a.txt b.txt broken filelink locked/ x/ .git/ node_modules/ z/ node_modules/pkg/ .git/config node_modules/pkg/i.js .git/objects/ empty/ .hid/ z/r .hid/h z/node_modules/ z/node_modules/q")]
    [DataRow("src/deep", ".dot a.txt b.txt broken filelink x/ x/src/ node_modules/ locked/ node_modules/pkg/ node_modules/pkg/i.js z/ empty/ z/r z/node_modules/ .hid/ z/node_modules/q .git/ src/ .git/config .git/objects/ .hid/h src/.k src/m.cs")]
    [DataRow("/src/deep", ".dot a.txt b.txt broken filelink .git/ .git/config .git/objects/ .hid/ .hid/h node_modules/ node_modules/pkg/ node_modules/pkg/i.js src/ src/.k src/m.cs x/ src/deep/ src/deep/n.cs x/src/ z/ locked/ z/r z/node_modules/ empty/ z/node_modules/q")]
    [DataRow("deep,z", ".dot a.txt b.txt broken filelink .hid/ .hid/h empty/ x/ src/ src/.k src/m.cs node_modules/ locked/ x/src/ .git/ .git/config node_modules/pkg/ node_modules/pkg/i.js .git/objects/")]
    [DataRow("a.txt", EverythingUnfollowed)]
    [DataRow("", EverythingUnfollowed)]
    [DataRow("SRC", EverythingUnfollowed)]
    [DataRow("z/", EverythingUnfollowed)]
    public async Task RunAsync_WalkerSkip_LeavesOutTheNamedDirectories(string skip, string expected) =>
        await AssertListsAsync(expected, MeasuredTree().System(), $"{FilesAndDirectories} --walker-skip={Native(skip)}");

    [TestMethod]
    [DataRow("src", "src/ src/.k src/m.cs src/deep/ src/deep/n.cs")]
    [DataRow("./src", "src/ src/.k src/m.cs src/deep/ src/deep/n.cs")]
    [DataRow("./", EverythingButSkipped)]
    [DataRow("src/deep", "src/deep/ src/deep/n.cs")]
    [DataRow("dirlink", "dirlink/ dirlink/.k dirlink/m.cs dirlink/deep/ dirlink/deep/n.cs")]
    [DataRow("locked", "locked/")]
    [DataRow("a.txt", "a.txt")]
    [DataRow("node_modules", "")]
    [DataRow("gone", "")]
    [DataRow("", "")]
    [DataRow("broken", "")]
    public async Task RunAsync_WalkerRoot_ListsTheRootAndWhatIsUnderIt(string root, string expected) =>
        await AssertListsAsync(expected, MeasuredTree().System(), $"{FilesAndDirectories} --walker-root={Native(root)}");

    [TestMethod]
    public async Task RunAsync_FullPathRoot_ListsFullPaths()
    {
        string root = Path.Join(ScriptedTree.Root, "z");

        string[] listed = await ListAsync(MeasuredTree().System(), $"{FilesAndDirectories} --walker-root={root}");

        CollectionAssert.AreEqual(new[] { root + Path.DirectorySeparatorChar, Path.Join(root, "r") }, listed);
    }

    [TestMethod]
    public async Task RunAsync_FileSystemRoot_IsListedWithOneSeparator()
    {
        // Measured on Linux: --walker=dir --walker-root=/, with every name in / skipped, lists "/" and not "//".
        FzfWalkerSettings settings = Settings($"{FilesAndDirectories} --walker=dir") with { Roots = ["/"], Skip = ["home"] };
        FzfWalkerSystem system = MeasuredTree().System() with { OnWindows = false, UsesForwardSlashes = true };

        string[] listed = await ListAsync(system, settings);

        CollectionAssert.AreEqual(new[] { "/" }, listed);
    }

    [TestMethod]
    public async Task RunAsync_ParentRootWithHiddenOff_IsNotTakenAsHidden() =>
        await AssertListsAsync("../ ../r ../deep/", new ScriptedTree().Directories("a", "a/deep").Files("a/r").System("a/deep"), "--walker=file,dir --walker-root=..");

    [TestMethod]
    public async Task RunAsync_HiddenRootWithHiddenOff_ListsNothing() =>
        await AssertListsAsync("", MeasuredTree().System(), "--walker=file,dir --walker-root=.hid");

    [TestMethod]
    [DataRow("src", "src/ src/.k src/m.cs src/deep/ src/deep/n.cs")]
    [DataRow("dirlink", "dirlink/ dirlink/.k dirlink/m.cs dirlink/deep/ dirlink/deep/n.cs")]
    [DataRow("gone", "")]
    public async Task RunAsync_RootWithLinksToItselfAndAbove_LeavesThemOut(string root, string expected) =>
        await AssertListsAsync(expected, MeasuredTree().System(), $"--walker=file,dir,follow --walker-root={root}");

    [TestMethod]
    public async Task RunAsync_LinkedRootWithLinkAboveItsTarget_LeavesTheLinkOut()
    {
        ScriptedTree tree = new ScriptedTree().Directories("here", "other", "other/deep").Files("other/f").Link("here/l", "../other/deep").Link("other/deep/up", "..");

        await AssertListsAsync("l/", tree.System("here"), "--walker=file,dir,follow --walker-root=l");
    }

    [TestMethod]
    public async Task RunAsync_LinkToADirectoryOnTheRootsPath_IsListedButNotEntered()
    {
        // Measured too; the rule is fastwalk's shouldTraverse, which looks at every parent of the link's path as it is written.
        ScriptedTree tree = new ScriptedTree().Directories("here", "other").Files("here/f").Link("here/l", "../other").Link("other/back", "../here");

        await AssertListsAsync("l/ l/back/", tree.System("here"), "--walker=file,dir,follow --walker-root=l");
    }

    [TestMethod]
    public async Task RunAsync_SeveralRoots_WalksThemInTurn()
    {
        FzfWalkerSettings settings = Settings(FilesAndDirectories) with { Roots = [Native("src/deep"), "z"] };

        string[] listed = await ListAsync(MeasuredTree().System(), settings);

        CollectionAssert.AreEqual(Listing("src/deep/ src/deep/n.cs z/ z/r"), listed);
    }

    [TestMethod]
    public async Task RunAsync_MissingRoot_LeavesOutTheRootsAfterIt()
    {
        FzfWalkerSettings settings = Settings(FilesAndDirectories) with { Roots = ["gone", "z"] };

        Assert.IsEmpty(await ListAsync(MeasuredTree().System(), settings));
    }

    [TestMethod]
    public async Task RunAsync_OneDirectory_ListsFilesThenLinksThenDirectoriesByName()
    {
        string[] listed = await ListAsync(new ScriptedTree().Directories("a", "D").Files("b", "Z").Link("c", "gone").System(), FilesAndDirectories);

        CollectionAssert.AreEqual(Listing("Z b c D/ a/"), listed);
    }

    [TestMethod]
    [DataRow("--walker=file,dir,follow")]
    [DataRow("--walker=file,dir")]
    public async Task RunAsync_Junction_IsListedAsAFileAmongTheLinks(string arguments)
    {
        // Measured on Windows: mklink /J junc src lists junc, neither junc\ nor what is in it.
        string[] listed = await ListAsync(new ScriptedTree().Directories("src").Files("src/f", "z").Junction("junc", "src").System(), arguments);

        CollectionAssert.AreEqual(Listing("z junc src/ src/f"), listed);
    }

    [TestMethod]
    public async Task RunAsync_JunctionAsRoot_ListsLinksToTheRootAndAboveItWithoutEnteringThem()
    {
        // Measured on Windows: with src\up -> . and src\out -> .., --walker-root=junc lists junc\up\ and junc\out\,
        // which --walker-root=src leaves out.
        ScriptedTree tree = new ScriptedTree().Directories("src").Files("src/f").Link("src/up", ".").Link("src/out", "..").Junction("junc", "src");

        await AssertListsAsync("junc/ junc/f junc/out/ junc/up/", tree.System(), "--walker=file,dir,follow --walker-root=junc");
        await AssertListsAsync("src/ src/f", tree.System(), "--walker=file,dir,follow --walker-root=src");
    }

    [TestMethod]
    public async Task RunAsync_NameWithANewline_IsOneCandidate()
    {
        string[] listed = await ListAsync(new ScriptedTree().Files("a\nb").System(), string.Empty);

        CollectionAssert.AreEqual(new[] { "a\nb" }, listed);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("src\\", false, "src\\\\ src\\m.cs")]
    [DataRow("src/", false, "src/\\ src/m.cs")]
    [DataRow("src\\", true, "src// src/m.cs")]
    [DataRow(".\\src", true, "src/ src/m.cs")]
    public async Task RunAsync_WindowsRoot_KeepsItsSeparatorAndTurnsSlashesUnderMsys(string root, bool msys, string expected)
    {
        FzfWalkerSystem system = new ScriptedTree().Directories("src").Files("src/m.cs").System() with { UsesForwardSlashes = msys };

        string[] listed = await ListAsync(system, $"{FilesAndDirectories} --walker-root={root}");

        CollectionAssert.AreEqual(expected.Split(' '), listed);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("src\\deep", false, "src\\")]
    [DataRow("\\deep", false, "src\\")]
    [DataRow("src/deep", false, "src\\ src\\deep\\")]
    [DataRow("src\\deep", true, "src/ src/deep/")]
    [DataRow("src/deep", true, "src/ src/deep/")]
    public async Task RunAsync_WindowsSkipPath_CountsOnlyWithBackslashesAndWithoutMsys(string skip, bool msys, string expected)
    {
        FzfWalkerSystem system = new ScriptedTree().Directories("src", "src/deep").System() with { UsesForwardSlashes = msys };

        string[] listed = await ListAsync(system, $"{FilesAndDirectories} --walker-skip={skip}");

        CollectionAssert.AreEqual(expected.Split(' '), listed);
    }

    [TestMethod]
    public async Task RunAsync_NoSync_ReplacesTheItemsWithTheFirstChunkAndEnds()
    {
        FzfWalkerSource source = Source(new ScriptedTree().Files("a", "b", "c").System(), new FzfReadSettings { ChunkSize = 2, Delimiter = (byte)'b' });

        await source.RunAsync(CancellationToken.None);

        CollectionAssert.AreEqual(new[] { "replace a|b", "c", "end" }, await UpdatesAsync(source));
    }

    [TestMethod]
    public async Task RunAsync_Sync_ShowsEverythingAtTheEnd()
    {
        FzfWalkerSource source = Source(new ScriptedTree().Files("a", "b", "c").System(), new FzfReadSettings { ChunkSize = 2, HoldsUntilEnd = true });

        await source.RunAsync(CancellationToken.None);

        CollectionAssert.AreEqual(new[] { "replace a|b|c end" }, await UpdatesAsync(source));
    }

    [TestMethod]
    public async Task RunAsync_Cancelled_EndsNormallyWithoutALastUpdate()
    {
        using CancellationTokenSource quit = new();
        ScriptedTree tree = new ScriptedTree().Files("a");
        tree.OnList = _ => quit.Cancel();
        FzfWalkerSource source = Source(tree.System(), new FzfReadSettings());

        await source.RunAsync(quit.Token);

        string[] updates = await UpdatesAsync(source);
        Assert.IsFalse(updates.Any(update => update.EndsWith("end", StringComparison.Ordinal)));
    }

    [TestMethod]
    public async Task RunAsync_UnexpectedFailure_ReachesTheCallerAndTheUpdates()
    {
        InvalidOperationException failure = new("defect");
        ScriptedTree tree = new() { OnList = _ => throw failure };
        FzfWalkerSource source = Source(tree.System(), new FzfReadSettings());

        Assert.AreSame(failure, await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => source.RunAsync(CancellationToken.None)));
        Assert.AreSame(failure, await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => source.Updates.Completion));
    }

    [TestMethod]
    public void Constructor_NullArgument_Throws()
    {
        FzfWalkerSettings walker = FzfWalkerSettings.Default;
        FzfReadSettings settings = new();
        FzfWalkerSystem system = new ScriptedTree().System();

        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfWalkerSource(null!, settings, system, TimeProvider.System));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfWalkerSource(walker, null!, system, TimeProvider.System));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfWalkerSource(walker, settings, null!, TimeProvider.System));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfWalkerSource(walker, settings, system, null!));
    }

    private const string EverythingUnfollowed = ".dot a.txt b.txt broken filelink .git/ .git/config x/ .git/objects/ .hid/ .hid/h x/src/ z/ locked/ x/src/deep/ empty/ x/src/deep/w node_modules/ z/r z/node_modules/ src/ z/node_modules/q node_modules/pkg/ node_modules/pkg/i.js src/.k src/m.cs src/deep/ src/deep/n.cs";

    private const string EverythingButSkipped = ".dot a.txt b.txt broken filelink locked/ x/ x/src/ x/src/deep/ x/src/deep/w .hid/ .hid/h empty/ z/ src/ z/r src/.k src/m.cs src/deep/ src/deep/n.cs";

    private static ScriptedTree MeasuredTree() => new ScriptedTree()
        .Directories("src", "src/deep", ".git", ".git/objects", "node_modules", "node_modules/pkg", ".hid", "empty", "z", "z/node_modules", "x", "x/src", "x/src/deep")
        .Files("b.txt", "a.txt", ".dot", "src/m.cs", "src/deep/n.cs", "src/.k", ".git/config", "node_modules/pkg/i.js", ".hid/h", "locked/l", "z/node_modules/q", "z/r", "x/src/deep/w")
        .Unreadable("locked")
        .Link("dirlink", "src").Link("filelink", "a.txt").Link("broken", "gone").Link("rootlink", "/")
        .Link("src/up", ".").Link("src/deep/toSrc", "..").Link("src/deep/toRoot", "../..");

    private static string Native(string path) => path.Replace('/', Path.DirectorySeparatorChar);

    private static string[] Listing(string paths) => Native(paths).Split(' ', StringSplitOptions.RemoveEmptyEntries);

    private static FzfWalkerSettings Settings(string arguments) => FzfWalkerSettings.From(
        FzfOptionsParser.Parse(arguments.Split(' ', StringSplitOptions.RemoveEmptyEntries), _ => null, _ => throw new InvalidOperationException(), _ => true).Options!);

    private static FzfWalkerSource Source(FzfWalkerSystem system, FzfReadSettings settings) =>
        new(FzfWalkerSettings.Default, settings, system, new ManualTimeProvider());

    private static async Task AssertListsAsync(string expected, FzfWalkerSystem system, string arguments)
    {
        string[] listed = await ListAsync(system, arguments);

        CollectionAssert.AreEqual(Listing(expected).Order(StringComparer.Ordinal).ToArray(), listed.Order(StringComparer.Ordinal).ToArray());
    }

    private static Task<string[]> ListAsync(FzfWalkerSystem system, string arguments) => ListAsync(system, Settings(arguments));

    private static async Task<string[]> ListAsync(FzfWalkerSystem system, FzfWalkerSettings settings)
    {
        FzfWalkerSource source = new(settings, new FzfReadSettings(), system, new ManualTimeProvider());
        await source.RunAsync(CancellationToken.None);
        List<string> listed = [];
        await foreach (FzfCandidateUpdate update in source.Updates.ReadAllAsync())
        {
            Assert.IsNull(update.FailedCommand);
            listed.AddRange(update.Chunks.SelectMany(chunk => chunk).Select(Encoding.UTF8.GetString));
        }

        return [.. listed];
    }

    private static async Task<string[]> UpdatesAsync(FzfWalkerSource source)
    {
        ChannelReader<FzfCandidateUpdate> updates = source.Updates;
        List<string> described = [];
        await foreach (FzfCandidateUpdate update in updates.ReadAllAsync())
        {
            string records = string.Join('|', update.Chunks.SelectMany(chunk => chunk).Select(Encoding.UTF8.GetString));
            string[] parts = [update.ReplacesItems ? "replace" : string.Empty, records, update.EndsCommand ? "end" : string.Empty];
            described.Add(string.Join(' ', parts.Where(part => part.Length > 0)));
        }

        return [.. described];
    }
}
