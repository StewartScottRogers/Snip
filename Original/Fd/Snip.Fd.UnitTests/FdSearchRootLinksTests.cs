using Snip.Fd.Options;

namespace Snip.Fd;

/// <summary>Search paths that are links, loops of links or links to nothing, as fd 10.5.2 takes them (measured, ADR-0479).</summary>
[TestClass]
public sealed class FdSearchRootLinksTests
{
    private string root = "";

    [TestInitialize]
    public void CreateTree()
    {
        string created = Directory.CreateTempSubdirectory("snip-fd-links-").FullName;

        // macOS reaches its temporary directory through a link, which -a resolves.
        root = OperatingSystem.IsWindows() ? created : FdPathFiles.RealUnixPath(created)!;
        Directory.CreateDirectory(Path.Join(root, "dir", "sub"));
        File.WriteAllText(Path.Join(root, "dir", "deep.rs"), "");
    }

    // .NET's recursive delete removes a symbolic link but fails on a junction.
    [TestCleanup]
    public void DeleteTree()
    {
        foreach (DirectoryInfo link in new DirectoryInfo(root).EnumerateDirectories().Where(child => child.LinkTarget is not null))
        {
            link.Delete();
        }

        Directory.Delete(root, recursive: true);
    }

    private (List<string> Roots, string Error) Resolve(string path, bool absolute = false)
    {
        using StringWriter error = new();
        FdOptions options = new() { SearchPaths = [path], AbsolutePath = absolute };
        return (FdSearchRoots.Resolve(options, root, error), error.ToString());
    }

    private void AssertRefused(string path)
    {
        (List<string> roots, string error) = Resolve(path);
        Assert.IsEmpty(roots);
        Assert.AreEqual($"[fd error]: Search path \"{path}\" is not a directory.\n", error);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Resolve_JunctionToNothing_IsNotADirectory()
    {
        DirectoryJunction.Create(Path.Join(root, "jnone"), Path.Join(root, "gone"));

        AssertRefused("jnone");
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Resolve_JunctionToItself_IsNotADirectory()
    {
        DirectoryJunction.Create(Path.Join(root, "self"), Path.Join(root, "self"));

        AssertRefused("self");
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Resolve_JunctionToAJunctionToNothing_IsNotADirectory()
    {
        DirectoryJunction.Create(Path.Join(root, "jnone"), Path.Join(root, "gone"));
        DirectoryJunction.Create(Path.Join(root, "second"), Path.Join(root, "jnone"));

        AssertRefused("second");
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Resolve_JunctionToADirectoryWithAbsolutePath_KeepsTheJunction()
    {
        DirectoryJunction.Create(Path.Join(root, "jdir"), Path.Join(root, "dir"));

        (List<string> roots, string error) = Resolve("jdir", absolute: true);

        Assert.AreEqual(Path.Join(root, "jdir"), roots.Single());
        Assert.AreEqual("", error);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow("ldir", "dir")]
    [DataRow("lldir", "dir")]
    [DataRow("ldir/", "dir")]
    [DataRow("ldir/sub", "dir/sub")]
    [DataRow("lsub/..", "dir")]
    public void Resolve_LinkWithAbsolutePath_FollowsEveryLink(string path, string expected)
    {
        Directory.CreateSymbolicLink(Path.Join(root, "ldir"), "dir");
        Directory.CreateSymbolicLink(Path.Join(root, "lldir"), "ldir");
        Directory.CreateSymbolicLink(Path.Join(root, "lsub"), "dir/sub");

        (List<string> roots, string error) = Resolve(path, absolute: true);

        Assert.AreEqual($"{root}/{expected}", roots.Single());
        Assert.AreEqual("", error);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Resolve_LinkWithoutAbsolutePath_KeepsTheLink()
    {
        Directory.CreateSymbolicLink(Path.Join(root, "ldir"), "dir");

        Assert.AreEqual("ldir", Resolve("ldir").Roots.Single());
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow("lnone")]
    [DataRow("loop")]
    [DataRow("lfile")]
    [DataRow("lfile/..")]
    [DataRow("dir/deep.rs/..")]
    [DataRow("dir/missing/..")]
    public void Resolve_PathLeadingToNoDirectoryOffWindows_IsNotADirectory(string path)
    {
        Directory.CreateSymbolicLink(Path.Join(root, "lnone"), "nothing");
        Directory.CreateSymbolicLink(Path.Join(root, "loop"), "loop");
        File.CreateSymbolicLink(Path.Join(root, "lfile"), "dir/deep.rs");

        AssertRefused(path);
    }
}
