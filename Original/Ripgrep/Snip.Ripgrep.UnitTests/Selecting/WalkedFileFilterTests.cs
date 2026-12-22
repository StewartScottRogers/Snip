using Snip.Walk;

namespace Snip.Ripgrep.Selecting;

[TestClass]
public sealed class WalkedFileFilterTests : IDisposable
{
    private readonly RipgrepFixture fixture = new();

    public void Dispose() => fixture.Dispose();

    [TestMethod]
    public void Accepts_Link_OnlyWhenLinksAreFollowed()
    {
        WalkEntry link = Entry("docs/readme.md", isLink: true);

        Assert.IsFalse(Filter(followsLinks: false).Accepts(link));
        Assert.IsTrue(Filter(followsLinks: true).Accepts(link));
    }

    [TestMethod]
    public void Accepts_FileOverTheLimit_IsLeftOut()
    {
        Assert.IsTrue(Filter(maxFileSize: 6).Accepts(Entry("src/sub/deep.txt")));
        Assert.IsFalse(Filter(maxFileSize: 5).Accepts(Entry("src/sub/deep.txt")));
    }

    [TestMethod]
    public void Accepts_FileThatCannotBeAskedAbout_IsKeptForTheSearchToReport()
    {
        WalkedFileFilter denied = new(false, null, new FileIdentity(1, 1), _ => throw new UnauthorizedAccessException(), _ => true);

        Assert.IsTrue(Filter(maxFileSize: 5).Accepts(Entry("nosuch")));
        Assert.IsTrue(denied.Accepts(Entry("docs/readme.md")));
    }

    [TestMethod]
    public void Accepts_StandardOutputsFile_IsLeftOut()
    {
        WalkedFileFilter filter = new(false, null, new FileIdentity(1, 1), path => new FileIdentity(1, path.EndsWith("deep.txt", StringComparison.Ordinal) ? 1UL : 2UL), _ => true);

        Assert.IsFalse(filter.Accepts(Entry("src/sub/deep.txt")));
        Assert.IsTrue(filter.Accepts(Entry("docs/readme.md")));
    }

    private static WalkedFileFilter Filter(bool followsLinks = false, ulong? maxFileSize = null) =>
        new(followsLinks, maxFileSize, null, _ => throw new NotSupportedException(), _ => true);

    private WalkEntry Entry(string path, bool isLink = false) =>
        new(path, Path.Join(fixture.Root, path), Path.GetFileName(path), 1, FileAttributes.Normal, IsDirectory: false, isLink);
}
