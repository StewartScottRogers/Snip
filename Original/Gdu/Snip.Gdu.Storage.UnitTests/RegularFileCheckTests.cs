using Snip.Gdu.Scanner;

namespace Snip.Gdu.Storage;

[TestClass]
public sealed class RegularFileCheckTests
{
    [TestMethod]
    [DataRow("NUL", true, true)]
    [DataRow("sub/nul", true, true)]
    [DataRow(@"\\.\NUL", true, true)]
    [DataRow("NUL", false, false)]
    [DataRow("NUL.json", true, false)]
    public void IsNulDevice_Path_IsTrueForTheNameOnWindows(string path, bool isWindows, bool expected) =>
        Assert.AreEqual(expected, RegularFileCheck.IsNulDevice(path, isWindows));

    [TestMethod]
    [DataRow(ScanEntryKind.RegularFile, 0L, 7UL, false, true)]
    [DataRow(ScanEntryKind.RegularFile, 1L, null, false, true)]
    [DataRow(ScanEntryKind.RegularFile, 0L, null, false, false)]
    [DataRow(ScanEntryKind.RegularFile, 0L, null, true, true)]
    [DataRow(ScanEntryKind.Directory, 1L, 7UL, false, false)]
    [DataRow(ScanEntryKind.SymbolicLink, 1L, 7UL, false, false)]
    [DataRow(ScanEntryKind.Other, 1L, 7UL, false, false)]
    public void IsRegularFile_Entry_IsFalseWhereAPipeLooksTheSame(ScanEntryKind kind, long size, ulong? inode, bool isWindows, bool expected) =>
        Assert.AreEqual(expected, RegularFileCheck.IsRegularFile(new ScanEntry("x", "/x", kind, size, 0, DateTimeOffset.UnixEpoch) { Inode = inode }, isWindows));

    [TestMethod]
    public void IsRegularFile_PipeSocketOrDevice_IsFalse() =>
        Assert.IsFalse(RegularFileCheck.IsRegularFile(AlteredScanFileSystem.PipeAt("/x") with { ApparentSize = 5 }, isWindows: false));
}
