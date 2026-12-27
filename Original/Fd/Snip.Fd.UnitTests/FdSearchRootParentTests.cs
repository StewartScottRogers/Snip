using Snip.Command.Abstractions;
using Snip.Walk;

namespace Snip.Fd;

/// <summary>A search path with <c>..</c> after a link lists what the system reaches on Linux and macOS (measured on fd 10.5.2, ADR-0489).</summary>
[TestClass]
[OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
public sealed class FdSearchRootParentTests
{
    private string root = "";

    [TestInitialize]
    public void CreateTree()
    {
        root = Directory.CreateTempSubdirectory("snip-fd-parent-").FullName;
        Directory.CreateDirectory(Path.Join(root, "dir", "sub"));
        File.WriteAllText(Path.Join(root, "dir", "deep.rs"), "");
        File.WriteAllText(Path.Join(root, "top.txt"), "");
        Directory.CreateSymbolicLink(Path.Join(root, "labs"), "dir/sub");
    }

    [TestCleanup]
    public void DeleteTree() => Directory.Delete(root, recursive: true);

    private (string Output, string Error) Find(params string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        FdCommand command = new(new FdSearch(FdPathFiles.WalkedDisk, FdPathFiles.IgnoreFiles, NoGlobalIgnoreFiles.Create(), FdEntryInspector.ForCurrentPlatform, TimeProvider.System), () => root);
        command.Run(new SnipInvocation(arguments, TextReader.Null, output, error, CancellationToken.None));
        return (output.ToString(), error.ToString());
    }

    [TestMethod]
    [DataRow("labs/..")]
    [DataRow("./labs/../")]
    public void Find_ParentOfALink_ListsTheFolderAboveTheLinksTarget(string searchPath)
    {
        (string output, string error) = Find(".", searchPath);

        string shown = searchPath.TrimEnd('/');
        Assert.AreEqual($"{shown}/deep.rs\n{shown}/sub/\n", output);
        Assert.AreEqual("", error);
    }

    [TestMethod]
    public void Find_FollowedLinkToNothingBelowTheParentOfALink_IsListedAsShown()
    {
        File.CreateSymbolicLink(Path.Join(root, "dir", "dangling"), "nothing");

        (string output, _) = Find("-u", "-L", "-t", "l", ".", "labs/..");

        Assert.AreEqual("labs/../dangling\n", output);
    }
}
