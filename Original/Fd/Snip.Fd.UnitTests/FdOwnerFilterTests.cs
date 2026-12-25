using Snip.Command.Abstractions;
using Snip.Fd.Filters;
using Snip.Ignore;
using Snip.Walk;

namespace Snip.Fd;

/// <summary><c>snip find -o</c> end to end, and the entry inspector's owner ids.</summary>
[TestClass]
public sealed class FdOwnerFilterTests
{
    private string root = string.Empty;

    [TestInitialize]
    public void CreateTree()
    {
        root = Path.Join(Path.GetTempPath(), "snip-fd-owner-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Join(root, "mine.txt"), "x");
    }

    [TestCleanup]
    public void DeleteTree() => Directory.Delete(root, recursive: true);

    private (int ExitCode, string Output, string Error) RunFind(params string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        FdSearch search = new(new DiskWalkFileSystem(listsAsRust: true), new DiskIgnoreFileSystem(), NoGlobalIgnoreFiles.Create(), FdEntryInspector.ForCurrentPlatform, TimeProvider.System);
        int exitCode = new FdCommand(search, () => Environment.CurrentDirectory).Run(new SnipInvocation([.. arguments, root], TextReader.Null, output, error, CancellationToken.None));
        return (exitCode, output.ToString(), error.ToString());
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Run_OwnerOnUnix_KeepsOnlyEntriesTheFilterMatches()
    {
        (uint userId, uint groupId) = UnixFileOwnerReader.Read(Path.Join(root, "mine.txt"))!.Value;
        Assert.IsTrue(new UnixAccountLookup().TryGetUserId(Environment.UserName, out uint currentUserId));
        Assert.AreEqual(currentUserId, userId, "lstat's user id is the user who created the file");

        (int ExitCode, string Output, string Error) owned = RunFind("-t", "f", "-o", $"{userId}:{groupId}", ".");
        (int ExitCode, string Output, string Error) notOwned = RunFind("-t", "f", "--owner", $"!{userId}", ".");

        Assert.AreEqual(0, owned.ExitCode);
        StringAssert.EndsWith(owned.Output, "mine.txt\n");
        Assert.AreEqual(string.Empty, owned.Error);
        Assert.AreEqual(0, notOwned.ExitCode);
        Assert.AreEqual(string.Empty, notOwned.Output);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Run_UnknownOwnerOnUnix_GivesClapsInvalidValueError()
    {
        (int exitCode, string output, string error) = RunFind("-o", "snip-no-such-user-zz", ".");

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(
            "error: invalid value 'snip-no-such-user-zz' for '--owner <user:group>': 'snip-no-such-user-zz' is not a recognized user name\n\nFor more information, try '--help'.\n",
            error);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Run_OwnerOnWindows_IsAnUnknownArgumentAsInFdForWindows()
    {
        (int exitCode, string output, string error) = RunFind("-o", "0", ".");

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(string.Empty, output);
        StringAssert.StartsWith(error, "error: unexpected argument '-o' found");
    }

    [TestMethod]
    public void Describe_ReadsOwner_FillsTheIdsTheReaderGives()
    {
        WalkEntry entry = EntryFor("mine.txt");
        FdEntryInspector inspector = new(new WindowsFdEntryTypeReader(), path => path == entry.FullPath ? (5u, 6u) : null);

        FilterEntry described = inspector.Describe(entry, entry.FullPath, types: null, readsLastWriteTime: false, readsOwner: true);

        Assert.AreEqual(5u, described.UserId);
        Assert.AreEqual(6u, described.GroupId);
    }

    [TestMethod]
    public void Describe_OwnerNotAsked_LeavesTheIdsNull()
    {
        FdEntryInspector inspector = new(new WindowsFdEntryTypeReader(), _ => (5u, 6u));

        FilterEntry described = inspector.Describe(EntryFor("mine.txt"), Path.Join(root, "mine.txt"), types: null);

        Assert.IsNull(described.UserId);
        Assert.IsNull(described.GroupId);
    }

    [TestMethod]
    public void Describe_NoOwnerReader_LeavesTheIdsNull()
    {
        FdEntryInspector inspector = new(new WindowsFdEntryTypeReader());

        FilterEntry described = inspector.Describe(EntryFor("mine.txt"), Path.Join(root, "mine.txt"), types: null, readsOwner: true);

        Assert.IsNull(described.UserId);
        Assert.IsNull(described.GroupId);
    }

    [TestMethod]
    public void Describe_UnreadableOwner_LeavesTheIdsNull()
    {
        FdEntryInspector inspector = new(new WindowsFdEntryTypeReader(), _ => null);

        FilterEntry described = inspector.Describe(EntryFor("mine.txt"), Path.Join(root, "mine.txt"), types: null, readsOwner: true);

        Assert.IsNull(described.UserId);
    }

    [TestMethod]
    public void AiHelp_ListsTheOwnerOption()
    {
        StringAssert.Contains(new FdCommand().AiHelp, "`-o`, `--owner <user:group>`");
    }

    [TestMethod]
    public void FilterBuilder_Owner_ReachesTheEntryFilter()
    {
        OwnerFilter owner = new(new OwnerCheck(3, false), null);

        EntryFilter filter = FdFilterBuilder.Build(new Options.FdOptions { Owner = owner }, TimeProvider.System, isWindows: false);

        Assert.AreSame(owner, filter.Owner);
    }

    private WalkEntry EntryFor(string name) =>
        new(name, Path.Join(root, name), name, 1, FileAttributes.Normal, IsDirectory: false, IsLink: false);
}
