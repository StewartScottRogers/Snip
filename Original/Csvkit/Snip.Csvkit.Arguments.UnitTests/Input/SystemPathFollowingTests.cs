using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Arguments.UnitTests.Input;

/// <summary>
/// Where a file whose path or link holds <c>..</c> is, over a fake disk: the answers are those measured from csvkit on Linux (ADR-0305).
/// </summary>
[TestClass]
public sealed class SystemPathFollowingTests
{
    private static readonly Dictionary<string, string> Links = new(StringComparer.Ordinal)
    {
        ["/w/in/relative"] = "../../far/./deep",
        ["/w/in/absolute"] = "/far/deep",
        ["/w/in/loop"] = "loop",
        ["/w/in/dangling"] = "nowhere",
        ["/far/deep/up.db"] = "../real.db",
        ["/w/in/relative/up.db"] = "../real.db", // the same link, seen through the one in front of it
        ["/w/in/twice.db"] = "relative/up.db",
        ["/w/in/fixed.db"] = "/far/deep/up.db",
    };

    private static readonly HashSet<string> Directories = new(StringComparer.Ordinal) { "/", "/w/", "/w/in/", "/w/in/book_x/", "/far/", "/far/deep/" };

    [TestMethod]
    [DataRow("book_a/b.csv", "book_a/b.csv", DisplayName = "No .. is left as it is")]
    [DataRow("book_..a/..b.csv", "book_..a/..b.csv", DisplayName = "Dots inside a name are no ..")]
    [DataRow("book_x/../../y.csv", "/w/y.csv", DisplayName = "The directory exists: upstream leaves the folder too")]
    [DataRow("missing/../../y.csv", "/w/in/missing/y.csv", DisplayName = "A missing directory: the path stays in it, so that opening it fails")]
    [DataRow("missing/../y/../z.csv", "/w/in/missing/z.csv", DisplayName = "The first missing directory decides")]
    [DataRow("../in/book_0.csv", "/w/in/book_0.csv", DisplayName = "A .. the user gave")]
    [DataRow("/w/in/../book_0.csv", "/w/book_0.csv", DisplayName = "An absolute path")]
    [DataRow("/../../../book_0.csv", "/book_0.csv", DisplayName = "The root is above itself")]
    [DataRow("relative/../../y.csv", "/y.csv", DisplayName = "A relative link is followed before the ..")]
    [DataRow("absolute/../y.csv", "/far/y.csv", DisplayName = "An absolute link is followed before the ..")]
    [DataRow("dangling/../y.csv", "/w/in/nowhere/y.csv", DisplayName = "A link to nothing")]
    [DataRow("loop/../y.csv", "/w/in/loop/y.csv", DisplayName = "A link to itself")]
    public void WithoutParentReferences_OffWindows_FollowsEachDirectory(string path, string expected)
    {
        SystemPathFollowing disk = new(Links.GetValueOrDefault, Directories.Contains);

        Assert.AreEqual(expected, disk.WithoutParentReferences(path, "/w/in", isWindows: false));
    }

    [TestMethod]
    public void WithoutParentReferences_OnWindows_IsThePathGiven()
    {
        SystemPathFollowing disk = new(Links.GetValueOrDefault, Directories.Contains);

        Assert.AreEqual("missing/../y.csv", disk.WithoutParentReferences("missing/../y.csv", "/w/in", isWindows: true));
    }

    [TestMethod]
    [DataRow("/w/in/real.db", "/w/in/real.db", DisplayName = "No link")]
    [DataRow("/w/in/dangling", "/w/in/nowhere", DisplayName = "A link to nothing")]
    [DataRow("/w/in/relative/up.db", "/far/real.db", DisplayName = "A link holding .. behind a link to a directory")]
    [DataRow("/w/in/twice.db", "/far/real.db", DisplayName = "A link to a link")]
    [DataRow("/w/in/fixed.db", "/far/real.db", DisplayName = "A link from the root")]
    public void WithoutFinalLinks_Path_IsTheFileTheSystemOpens(string path, string expected)
    {
        SystemPathFollowing disk = new(Links.GetValueOrDefault, Directories.Contains);

        Assert.AreEqual(expected, disk.WithoutFinalLinks(path));
    }

    [TestMethod]
    public void WithoutFinalLinks_LinkToItself_Fails()
    {
        SystemPathFollowing disk = new(Links.GetValueOrDefault, Directories.Contains);

        Assert.ThrowsExactly<IOException>(() => disk.WithoutFinalLinks("/w/in/loop"));
    }

    [TestMethod]
    public void ReadLinkText_PathThatIsNoLink_IsNull()
    {
        Assert.IsNull(SystemPathFollowing.ReadLinkText(Path.GetTempPath()));
    }
}
