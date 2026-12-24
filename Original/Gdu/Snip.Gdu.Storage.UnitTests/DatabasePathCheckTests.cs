using Snip.Gdu.Scanner;

namespace Snip.Gdu.Storage;

[TestClass]
public sealed class DatabasePathCheckTests
{
    private const string NotRegular = "it is not a regular file";

    // Nothing is there, so an attempt to open it would give another refusal.
    private static readonly string NowhereToOpen = Path.Join(Path.GetTempPath(), "snip-gdu-check-" + Guid.NewGuid().ToString("N"));

    /// <summary>With a size, as a file with contents would be opened.</summary>
    [TestMethod]
    [DataRow(0L)]
    [DataRow(5000L)]
    public void FindRefusal_PipeSocketOrDevice_IsRefusedWithoutOpeningIt(long size) =>
        Assert.AreEqual(NotRegular, RefusalOf(AlteredScanFileSystem.PipeAt(NowhereToOpen) with { ApparentSize = size }));

    [TestMethod]
    [DataRow(ScanEntryKind.SymbolicLink)]
    [DataRow(ScanEntryKind.Directory)]
    [DataRow(ScanEntryKind.Other)]
    public void FindRefusal_NoFile_IsRefusedWithoutOpeningIt(ScanEntryKind kind) =>
        Assert.AreEqual(NotRegular, RefusalOf(Seen(5000) with { Kind = kind, Inode = 7 }));

    [TestMethod]
    [DataRow(true, null, null)]
    [DataRow(false, 7UL, null)]
    [DataRow(false, null, NotRegular)]
    public void FindRefusal_EmptyFile_IsRefusedWhereAPipeLooksTheSame(bool isWindows, ulong? inode, string? expected) =>
        Assert.AreEqual(expected, RefusalOf(Seen(0) with { Inode = inode }, isWindows));

    [TestMethod]
    public void FindRefusal_FileWithContentsWithoutLStat_IsOpened() =>
        Assert.AreEqual($"open {NowhereToOpen}: no such file or directory", RefusalOf(Seen(1), isWindows: false));

    [TestMethod]
    [DataRow("NUL", true, NotRegular)]
    [DataRow("sub/nul", true, NotRegular)]
    [DataRow(@"\\.\NUL", true, NotRegular)]
    [DataRow("NUL", false, null)]
    [DataRow("NULL", true, null)]
    public void FindRefusal_NulDevice_IsRefusedOnWindowsAlone(string path, bool isWindows, string? expected)
    {
        AlteredScanFileSystem files = new() { IsWindows = isWindows, See = _ => null };

        Assert.AreEqual(expected, new DatabasePathCheck(path, isWindows, files).FindRefusal());
    }

    private static ScanEntry Seen(long size) =>
        new(Path.GetFileName(NowhereToOpen), NowhereToOpen, ScanEntryKind.RegularFile, size, 0, DateTimeOffset.UnixEpoch);

    private static string? RefusalOf(ScanEntry seen, bool isWindows = false) =>
        new DatabasePathCheck(NowhereToOpen, windows: false, new AlteredScanFileSystem { IsWindows = isWindows, See = _ => seen }).FindRefusal();
}
