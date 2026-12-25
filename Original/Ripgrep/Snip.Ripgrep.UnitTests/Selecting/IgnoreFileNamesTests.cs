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

        Assert.AreEqual(shown, Names(isWindows: true).Name(Full(file), new WalkedRoot(Full("r"), root)));
    }

    [TestMethod]
    [DataRow(".ignore")]
    [DataRow("r/.gitignore")]
    [DataRow("r/.git/info/exclude")]
    public void Name_FileAboveTheRoot_IsCanonical(string file)
    {
        WalkedRoot root = new(Full("r/s"), "s");

        Assert.AreEqual(@"\\?\" + Full(file), Names(isWindows: true).Name(Full(file), root));
        Assert.AreEqual(Full(file), Names(isWindows: false).Name(Full(file), root));
    }

    [TestMethod]
    public void Name_FileAboveTheRootOnAShare_IsCanonicalAsRustHasIt()
    {
        string share = @"\\host" + Path.DirectorySeparatorChar + "share" + Path.DirectorySeparatorChar;

        Assert.AreEqual(@"\\?\UNC\" + share[2..] + ".ignore", Names(isWindows: true).Name(share + ".ignore", new WalkedRoot(share + "r", "r")));
    }

    // As rg 16.0.0 names one folder given in several forms.
    [TestMethod]
    [DataRow(@"Q:\a", @"\\?\Q:\a")]
    [DataRow(@"q:\a", @"\\?\Q:\a")]
    [DataRow(@"\\?\Q:\a", @"\\?\Q:\a")]
    [DataRow(@"\\.\q:\a", @"\\?\Q:\a")]
    [DataRow(@"\\host\share\a", @"\\?\UNC\host\share\a")]
    [DataRow(@"\\?\UNC\host\share\a", @"\\?\UNC\host\share\a")]
    public void Canonical_EveryFormOfAWindowsPath_IsOne(string path, string expected)
    {
        Assert.AreEqual(expected, Names(isWindows: true).Canonical(path));
        Assert.AreEqual(path, Names(isWindows: false).Canonical(path));
    }

    [TestMethod]
    [DataRow("other/.ignore")]
    [DataRow("r/named")]
    public void Name_FileNamedOnTheCommandLine_IsAsGiven(string file) =>
        Assert.AreEqual(Full(file), Names(isWindows: true).Name(Full(file), new WalkedRoot(Full("r"), "r")));

    [TestMethod]
    public void IsIgnoreFile_KindTurnedOff_IsNone()
    {
        IgnoreFileNames none = new(new IgnoreOptions { UseDotIgnore = false, UseGitIgnore = false, UseGitExclude = false }, isWindows: true);

        Assert.IsFalse(none.IsIgnoreFile(Full("r/.ignore")));
        Assert.IsFalse(Names(isWindows: true).IsIgnoreFile(Full("r/.git")));
        Assert.IsTrue(Names(isWindows: true).IsIgnoreFile(Full("r/info/exclude")));
    }

    private static string Full(string path) => Top + RipgrepFixture.Native(path);

    private static IgnoreFileNames Names(bool isWindows) => new(new IgnoreOptions { CustomFileNames = [".rgignore"] }, isWindows);
}
