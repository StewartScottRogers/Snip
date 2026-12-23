namespace Snip.Gdu.Scanner.Annex;

[TestClass]
public sealed class AnnexedFileScanTests
{
    private const string Key = ".git/annex/objects/E-s5000--x";

    /// <summary>As gdu 6.0.0 was measured: Linux keeps the link's own disk usage, Windows takes the size for it.</summary>
    [TestMethod]
    [DataRow(false, "gone:5000:58:@")]
    [DataRow(true, "gone:5000:5000:@")]
    public async Task ScanAsync_FollowedLinkToAnAbsentAnnexedFile_CountsTheSizeInItsKey(bool windows, string expected)
    {
        ScanOutcome outcome = await ScanAsync(NewDisk(windows).AddLink("/r/gone", Key), new ScanOptions { FollowSymlinks = true, ShowAnnexedSize = true });

        Assert.AreEqual(expected, Describe(outcome));
        Assert.IsEmpty(outcome.Warnings);
    }

    [TestMethod]
    public async Task ScanAsync_FollowedLinkToAnAnnexedFileThatIsThere_CountsTheFile()
    {
        InMemoryScanFileSystem disk = NewDisk(windows: false).AddFile("/r/" + Key, 70).AddLink("/r/here", Key);

        ScanOutcome outcome = await ScanAsync(disk, new ScanOptions { FollowSymlinks = true, ShowAnnexedSize = true });

        Assert.AreEqual("here:70:140: ", Describe(outcome));
    }

    [TestMethod]
    public async Task ScanAsync_LinkNotFollowed_StaysTheLinkItIs()
    {
        ScanOutcome outcome = await ScanAsync(NewDisk(windows: false).AddLink("/r/gone", Key), new ScanOptions { ShowAnnexedSize = true });

        Assert.AreEqual("gone:29:58:@", Describe(outcome));
    }

    [TestMethod]
    [DataRow(false, Key)]
    [DataRow(true, "annex/E-s5000--x")]
    public async Task ScanAsync_NotAskedForOrNoAnnexedFile_ReportsTheBrokenLink(bool showAnnexedSize, string linkText)
    {
        ScanOutcome outcome = await ScanAsync(NewDisk(windows: false).AddLink("/r/gone", linkText), new ScanOptions { FollowSymlinks = true, ShowAnnexedSize = showAnnexedSize });

        Assert.AreEqual(string.Empty, Describe(outcome));
        Assert.HasCount(1, outcome.Warnings);
    }

    private static InMemoryScanFileSystem NewDisk(bool windows) => new InMemoryScanFileSystem(windows).AddDirectory("/work").AddDirectory("/r");

    private static Task<ScanOutcome> ScanAsync(InMemoryScanFileSystem disk, ScanOptions options) =>
        new DirectoryScanner(disk, IncludeEverythingScanFilter.Instance, options).ScanAsync(["/r"], CancellationToken.None);

    private static string Describe(ScanOutcome outcome) =>
        string.Join(' ', ((DiskDirectory)outcome.Root!).Children.Select(child => $"{child.Name}:{child.ApparentSize}:{child.DiskUsage}:{child.Flag}"));
}
