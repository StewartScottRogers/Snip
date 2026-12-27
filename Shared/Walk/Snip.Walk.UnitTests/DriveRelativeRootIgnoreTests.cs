using Snip.Ignore;

namespace Snip.Walk;

/// <summary>A root such as <c>Q:</c> reads the ignore files of the working directory when that is on drive Q, whatever drive the process is on.</summary>
[TestClass]
[OSCondition(OperatingSystems.Windows)]
public sealed class DriveRelativeRootIgnoreTests
{
    [TestMethod]
    public async Task WalkAsync_DriveRelativeRootOnTheWorkingDirectorysDrive_ReadsThatFoldersIgnoreFile()
    {
        // No computer the tests run on needs a drive Q: the file system is held in memory.
        FakeFileSystem files = new FakeFileSystem()
            .Directory(@"Q:\").Directory(@"Q:\w").File(@"Q:\w\.ignore", "skipped\n").File(@"Q:\w\skipped").File(@"Q:\w\kept");
        WalkOptions options = new() { NameOrder = StringComparer.Ordinal, Ignore = new IgnoreOptions() };
        RecordingVisitor visitor = new();

        await new DirectoryWalker(options, files, files).WalkAsync(["Q:"], @"Q:\w", visitor);

        Assert.AreEqual("Q: Q:kept", visitor.Paths);
    }
}
