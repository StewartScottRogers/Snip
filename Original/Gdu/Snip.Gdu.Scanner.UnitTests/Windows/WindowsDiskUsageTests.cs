namespace Snip.Gdu.Scanner.Windows;

[TestClass]
public sealed class WindowsDiskUsageTests
{
    private const FileAttributes Plain = FileAttributes.Archive;
    private const string FullPath = @"C:\t\file";

    [TestMethod]
    [DataRow(Plain, 5000L, DisplayName = "plain")]
    [DataRow(Plain | FileAttributes.Offline, 5000L, DisplayName = "offline")]
    [DataRow(Plain | FileAttributes.Compressed, 4096L, DisplayName = "compressed")]
    [DataRow(Plain | FileAttributes.SparseFile, 4096L, DisplayName = "sparse")]
    [DataRow(Plain | WindowsDiskUsage.RecallOnOpen, 0L, DisplayName = "recalled on open")]
    [DataRow(Plain | WindowsDiskUsage.RecallOnDataAccess, 0L, DisplayName = "recalled on data access")]
    [DataRow(FileAttributes.SparseFile | FileAttributes.ReparsePoint | WindowsDiskUsage.RecallOnDataAccess, 0L, DisplayName = "online-only and sparse")]
    public void Of_EachAttribute_FollowsGdu(FileAttributes attributes, long expected) =>
        Assert.AreEqual(expected, WindowsDiskUsage.Of(attributes, 5000, FullPath, _ => 4096));

    [TestMethod]
    [DataRow(Plain)]
    [DataRow(FileAttributes.SparseFile | WindowsDiskUsage.RecallOnOpen)]
    [DataRow(FileAttributes.Compressed | WindowsDiskUsage.RecallOnDataAccess)]
    public void Of_PlainOrOnlineOnlyFile_IsNotAskedAbout(FileAttributes attributes) =>
        WindowsDiskUsage.Of(attributes, 5000, FullPath, path => throw new AssertFailedException(path));

    [TestMethod]
    public void Of_CompressedFileWhoseSizeOnDiskCannotBeRead_IsTheApparentSize()
    {
        string? asked = null;

        long usage = WindowsDiskUsage.Of(FileAttributes.Compressed, 5000, FullPath, path =>
        {
            asked = path;
            return null;
        });

        Assert.AreEqual(5000, usage);
        Assert.AreEqual(FullPath, asked);
    }
}
