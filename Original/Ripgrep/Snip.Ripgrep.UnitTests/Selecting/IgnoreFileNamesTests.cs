using Snip.Ignore;

namespace Snip.Ripgrep.Selecting;

/// <summary>Pins how ignore files are named. Paths are written with <c>/</c> and turned into the platform's.</summary>
[TestClass]
public sealed class IgnoreFileNamesTests
{
    private static readonly string Top = Path.GetPathRoot(Path.GetFullPath("/"))!;

    [TestMethod]
    [DataRow("r/.ignore", "sub/", "sub/.ignore", DisplayName = "In the root")]
    [DataRow("r/s/.gitignore", ".", "./s/.gitignore", DisplayName = "Below it")]
    public void Name_FileInTheWalk_StartsWithTheRootAsGiven(string file, string root, string expected)
    {
        // What is given keeps its separators, and what is joined to it has the platform's.
        string shown = root.TrimEnd('/') + (root.EndsWith('/') ? "/" : Path.DirectorySeparatorChar) + RipgrepFixture.Native(expected[(root.TrimEnd('/').Length + 1)..]);

        Assert.AreEqual(shown, Names().Name(Full(file), new WalkedRoot(Full("r"), root)));
    }

    [TestMethod]
    public void Name_FileBelowARootThatEndsInASeparator_StartsWithTheRootAsGiven() =>
        Assert.AreEqual("/" + RipgrepFixture.Native("s/.ignore"), Names().Name(Full("s/.ignore"), new WalkedRoot(Top, "/")));

    [TestMethod]
    [DataRow(@"\\?\Q:\.ignore")]
    [DataRow(@"\\?\Q:\r\.git\info\exclude")]
    [DataRow(@"\\?\UNC\host\share\.gitignore")]
    public void Name_FileAboveTheRoot_IsItsRealPath(string file) =>
        Assert.AreEqual(file, Names().Name(file, new WalkedRoot(Full("r/s"), "s")));

    [TestMethod]
    public void Name_ExcludeFileWithoutTheLongPathPrefix_KeepsRgsSlash() =>
        Assert.AreEqual(Full("main/.git/") + "info/exclude", Names().Name(Full("main/.git/info/exclude"), new WalkedRoot(Full("r"), "r")));

    [TestMethod]
    [DataRow("other/.ignore")]
    [DataRow("r/named")]
    public void Name_FileNamedOnTheCommandLine_IsAsGiven(string file) =>
        Assert.AreEqual(Full(file), Names().Name(Full(file), new WalkedRoot(Full("r"), "r")));

    [TestMethod]
    public void IsIgnoreFile_KindTurnedOff_IsNone()
    {
        IgnoreFileNames none = new(new IgnoreOptions { UseDotIgnore = false, UseGitIgnore = false, UseGitExclude = false });

        Assert.IsFalse(none.IsIgnoreFile(Full("r/.ignore")));
        Assert.IsFalse(Names().IsIgnoreFile(Full("r/.git")));
        Assert.IsTrue(Names().IsIgnoreFile(Full("r/info/exclude")));
    }

    private static string Full(string path) => Top + RipgrepFixture.Native(path);

    private static IgnoreFileNames Names() => new(new IgnoreOptions { CustomFileNames = [".rgignore"] });
}
