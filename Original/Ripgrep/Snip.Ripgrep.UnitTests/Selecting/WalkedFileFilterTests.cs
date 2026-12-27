using Snip.Ripgrep.Logging;
using Snip.Ripgrep.Options.Flags;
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

        // A followed link is as long as what it leads to.
        Assert.IsFalse(Filter(followsLinks: true, maxFileSize: 1).Accepts(link));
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
        WalkedFileFilter denied = new(false, null, new FileIdentity(1, 1), _ => throw new UnauthorizedAccessException(), _ => true, isWindows: true);

        Assert.IsTrue(Filter(maxFileSize: 5).Accepts(Entry("nosuch")));
        Assert.IsTrue(denied.Accepts(Entry("docs/readme.md")));
    }

    [TestMethod]
    public void Accepts_StandardOutputsFile_IsLeftOut()
    {
        WalkedFileFilter filter = new(false, null, new FileIdentity(1, 1), path => new FileIdentity(1, path.EndsWith("deep.txt", StringComparison.Ordinal) ? 1UL : 2UL), _ => true, isWindows: true);

        Assert.IsFalse(filter.Accepts(Entry("src/sub/deep.txt")));
        Assert.IsTrue(filter.Accepts(Entry("docs/readme.md")));
    }

    [TestMethod]
    [DataRow(false, 7, false, "ignoring ./x: failed to pass haystack filter", DisplayName = "A link as long as the limit")]
    [DataRow(false, 6, false, "ignoring ./x: 7 bytes", DisplayName = "A link that is longer")]
    [DataRow(true, 6, false, "ignoring ./x: failed to pass haystack filter", DisplayName = "A link on Windows has no length")]
    [DataRow(false, 6, true, "ignoring ./x: failed to pass haystack filter", DisplayName = "Nor has what a followed link leads to when it is no file")]
    public void Explain_BrokenLink_TellsWhyItIsLeftOut(bool isWindows, long limit, bool followsLinks, string expected)
    {
        string path = Path.Join(fixture.Root, "broken");
        if (!TryLink(path, "nowhere"))
        {
            Assert.Inconclusive("This account may not make links.");
        }

        using StringWriter error = new();
        WalkedFileFilter filter = new(followsLinks, (ulong)limit, null, _ => default, _ => false, isWindows);
        WalkEntry entry = Entry("broken", isLink: true);

        Assert.IsFalse(filter.Accepts(entry));
        filter.Explain(LogTo(error), entry, "./x");

        StringAssert.EndsWith(error.ToString(), expected + "\n");
    }

    [TestMethod]
    public void Explain_StandardOutputsFileOrADirectory_SaysNothing()
    {
        using StringWriter error = new();
        FileIdentity output = new(1, 1);

        new WalkedFileFilter(false, null, output, _ => output, _ => true, isWindows: true).Explain(LogTo(error), Entry("docs/readme.md"), "x");
        new WalkedFileFilter(false, null, null, _ => default, _ => false, isWindows: true).Explain(LogTo(error), Entry("docs", isLink: true), "x");

        Assert.AreEqual(string.Empty, error.ToString());
    }

    [TestMethod]
    public void Explain_NamedPipe_IsNotAFile()
    {
        using StringWriter error = new();

        new WalkedFileFilter(false, null, null, _ => default, _ => false, isWindows: false).Explain(LogTo(error), Entry("nosuch"), "./pipe");

        StringAssert.EndsWith(error.ToString(), "haystack.rs:70: ignoring ./pipe: failed to pass haystack filter\n");
    }

    private static bool TryLink(string path, string target)
    {
        try
        {
            File.CreateSymbolicLink(path, target);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static RipgrepLog LogTo(StringWriter error) => RipgrepLog.For(new RipgrepMessages(new RipgrepErrorWriter(error, isTerminal: false), true, true), RipgrepLogLevel.Debug, isWindows: false)!;

    private static WalkedFileFilter Filter(bool followsLinks = false, ulong? maxFileSize = null) =>
        new(followsLinks, maxFileSize, null, _ => throw new NotSupportedException(), _ => true, isWindows: true);

    private WalkEntry Entry(string path, bool isLink = false) =>
        new(path, Path.Join(fixture.Root, RipgrepFixture.Native(path)), Path.GetFileName(path), 1, FileAttributes.Normal, IsDirectory: false, isLink);
}
