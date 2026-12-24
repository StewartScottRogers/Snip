namespace Snip.Gdu.Scanner.Unix;

[TestClass]
public sealed class UnixFileStatusTests
{
    // gdu 6.0.0 on Linux marks a socket and a symbolic link with '@', and lists a pipe as a file.
    [TestMethod]
    [DataRow(0x81A4u, ScanEntryKind.RegularFile)]
    [DataRow(0x41EDu, ScanEntryKind.Directory)]
    [DataRow(0xA1FFu, ScanEntryKind.SymbolicLink)]
    [DataRow(0xC1EDu, ScanEntryKind.Other)]
    [DataRow(0x11A4u, ScanEntryKind.RegularFile)]
    [DataRow(0x2190u, ScanEntryKind.RegularFile)]
    [DataRow(0x61B0u, ScanEntryKind.RegularFile)]
    [DataRow(0u, ScanEntryKind.RegularFile)]
    public void KindOf_EachType_IsWhatGduTakesItFor(uint mode, ScanEntryKind expected) =>
        Assert.AreEqual(expected, UnixFileStatus.KindOf(mode));

    [TestMethod]
    [DataRow(0x11A4u, true)]
    [DataRow(0xC1EDu, true)]
    [DataRow(0x2190u, true)]
    [DataRow(0x61B0u, true)]
    [DataRow(0x81A4u, false)]
    [DataRow(0x41EDu, false)]
    [DataRow(0xA1FFu, false)]
    [DataRow(0u, false)]
    public void IsPipeSocketOrDevice_EachType_IsTrueOfThoseThree(uint mode, bool expected) =>
        Assert.AreEqual(expected, new UnixFileStatus(1, 1, 1, 0, 0) { Mode = mode }.IsPipeSocketOrDevice);

    [TestMethod]
    [DataRow(long.MinValue, 0L)]
    [DataRow(long.MaxValue, long.MaxValue)]
    [DataRow(0L, long.MinValue)]
    [DataRow(253402300799L, 999_999_999L)]
    public void ModificationTime_AnyNumbersAFileSystemHolds_IsATime(long seconds, long nanoseconds)
    {
        UnixFileStatus status = new(1, 1, 1, 0, 0) { ModificationSeconds = seconds, ModificationNanoseconds = nanoseconds };

        long expected = Math.Clamp(seconds, DateTimeOffset.MinValue.ToUnixTimeSeconds(), DateTimeOffset.MaxValue.ToUnixTimeSeconds());
        Assert.AreEqual(expected, status.ModificationTime.ToUnixTimeSeconds());
    }
}
