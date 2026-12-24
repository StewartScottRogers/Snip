using Snip.Eza.Metadata;
using Snip.Eza.Tree;

namespace Snip.Eza;

/// <summary>Pins the paths <c>snip list --absolute=follow</c> prints through symbolic links, as measured on eza 0.23.5.</summary>
[TestClass]
public sealed class EzaAbsoluteFollowTests
{
    private static readonly string Prefix = OperatingSystem.IsWindows() ? @"\\?\" : string.Empty;
    private static readonly string[] Follow = ["--absolute=follow", "--no-quotes"];

    [TestMethod]
    [DataRow("dl")]
    [DataRow("dll")]
    [DataRow("dl/")]
    public void Run_ALinkToADirectory_PrintsItsEntriesUnderTheDirectorysOwnPath(string argument)
    {
        using EzaFixture fixture = Linked();

        (int exitCode, string output, _) = fixture.Run([.. Follow, "-1", fixture.PathOf(argument)]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual($"{RealPath(fixture, "src", "main.rs")}\n{RealPath(fixture, "src", "sub")}\n", output);
    }

    [TestMethod]
    public void Run_RecursionBelowALink_HeadsByTheLinkAndPrintsTheDirectorysOwnPath()
    {
        using EzaFixture fixture = Linked();

        (_, string output, _) = fixture.Run([.. Follow, "-R", "-1", fixture.PathOf("dl")]);

        Assert.AreEqual(
            $"{RealPath(fixture, "src", "main.rs")}\n{RealPath(fixture, "src", "sub")}\n\n{fixture.PathOf("dl", "sub")}:\n{RealPath(fixture, "src", "sub", "lib.rs")}\n",
            output);
    }

    [TestMethod]
    public void Run_ALinkToALinkListedItself_PrintsTheDirectorysOwnPathAndTheStoredTarget()
    {
        using EzaFixture fixture = Linked();

        (_, string output, _) = fixture.Run([.. Follow, "-1", "-d", fixture.PathOf("dll")]);

        Assert.AreEqual($"{RealPath(fixture, "src")} -> dl\n", output);
    }

    [TestMethod]
    public void Run_LinksThatLeadToEachOther_EndsAndPrintsTheLinksOwnPath()
    {
        using EzaFixture fixture = new();
        AddLoopedLink(fixture, "loopa", "loopb");
        AddLoopedLink(fixture, "loopb", "loopa");

        (int exitCode, string output, _) = fixture.Run([.. Follow, "-1", fixture.PathOf("loopa")]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual($"{RealPath(fixture, "loopa")} -> loopb\n", output);
    }

    [TestMethod]
    public void Run_TreeThroughALinkToADirectoryAboveIt_EndsAtTheLevel()
    {
        using EzaFixture fixture = new();
        fixture.LinkDirectory(fixture.PathOf("src", "sub", "up"), "..");

        (_, string output, _) = fixture.Run([.. Follow, "-T", "--follow-symlinks", "-L", "3", fixture.PathOf("src", "sub")]);

        string source = RealPath(fixture, "src");
        string sub = RealPath(fixture, "src", "sub");
        string library = RealPath(fixture, "src", "sub", "lib.rs");
        Assert.AreEqual(
            $"{sub}\n├── {library}\n└── {source} -> ..\n    ├── {RealPath(fixture, "src", "main.rs")}\n    └── {sub}\n        ├── {library}\n        └── {source}\n",
            output);
    }

    [TestMethod]
    public void Run_TreeThroughALinkToADirectoryAboveItWithoutALevel_Ends()
    {
        using EzaFixture fixture = new();
        fixture.LinkDirectory(fixture.PathOf("src", "sub", "up"), "..");

        (int exitCode, string output, _) = fixture.Run([.. Follow, "-T", "--follow-symlinks", fixture.PathOf("src")]);

        Assert.AreEqual(0, exitCode);
        Assert.EndsWith($"{RealPath(fixture, "src")} -> ..\n", output);
    }

    private static EzaFixture Linked()
    {
        EzaFixture fixture = new();
        fixture.LinkDirectory(fixture.PathOf("dl"), "src");
        fixture.LinkDirectory(fixture.PathOf("dll"), "dl");
        return fixture;
    }

    private static void AddLoopedLink(EzaFixture fixture, string name, string target)
    {
        File.CreateSymbolicLink(fixture.PathOf(name), target);
        fixture.AddLink(fixture.PathOf(name), target, null);
    }

    // The temporary directory itself may be below a link, as on macOS.
    private static string RealPath(EzaFixture fixture, params string[] names) =>
        Prefix + Path.Join([new FileSystemDirectorySource((_, _) => new EntryMetadata(EntryKind.File, 0)).IdentityOf(fixture.Root), .. names]);
}
