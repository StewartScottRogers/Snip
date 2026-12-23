using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace Snip.Gdu.Scanner.Unix;

[TestClass]
public sealed class StatLayoutTests
{
    [TestMethod]
    public void For_EachPlatformAndProcessor_ChoosesItsLayoutOrNone()
    {
        Assert.AreSame(StatLayout.LinuxX64, StatLayout.For(linux: true, macOS: false, Architecture.X64));
        Assert.AreSame(StatLayout.LinuxGeneric64, StatLayout.For(linux: true, macOS: false, Architecture.Arm64));
        Assert.AreSame(StatLayout.LinuxGeneric64, StatLayout.For(linux: true, macOS: false, Architecture.RiscV64));
        Assert.AreSame(StatLayout.LinuxGeneric64, StatLayout.For(linux: true, macOS: false, Architecture.LoongArch64));
        Assert.AreSame(StatLayout.MacArm64, StatLayout.For(linux: false, macOS: true, Architecture.Arm64));
        Assert.AreSame(StatLayout.MacX64, StatLayout.For(linux: false, macOS: true, Architecture.X64));
        Assert.IsNull(StatLayout.For(linux: true, macOS: false, Architecture.Arm));
        Assert.IsNull(StatLayout.For(linux: false, macOS: true, Architecture.Arm));
        Assert.IsNull(StatLayout.For(linux: false, macOS: false, Architecture.X64));
    }

    [TestMethod]
    public void Functions_EachLayout_TriesTheModernNameBeforeGlibcsLegacyOne()
    {
        CollectionAssert.AreEqual(new[] { LStatFunction.LinuxLStat, LStatFunction.LinuxLegacyLStatVersion1 }, StatLayout.LinuxX64.Functions.ToArray());
        CollectionAssert.AreEqual(new[] { LStatFunction.LinuxLStat, LStatFunction.LinuxLegacyLStatVersion0 }, StatLayout.LinuxGeneric64.Functions.ToArray());
        CollectionAssert.AreEqual(new[] { LStatFunction.MacLStat }, StatLayout.MacArm64.Functions.ToArray());
        CollectionAssert.AreEqual(new[] { LStatFunction.MacLStatInode64 }, StatLayout.MacX64.Functions.ToArray());
    }

    [TestMethod]
    public void Decode_LinuxX64Structure_ReadsEachFieldFromGlibcsOffsets()
    {
        // struct stat on x86-64: st_dev@0 (8), st_ino@8 (8), st_nlink@16 (8), st_mode@24 (4), ..., st_size@48, st_blksize@56, st_blocks@64.
        byte[] buffer = new byte[144];
        BinaryPrimitives.WriteUInt64LittleEndian(buffer.AsSpan(0), 0x0000_0001_0000_0830);
        BinaryPrimitives.WriteUInt64LittleEndian(buffer.AsSpan(8), 30927);
        BinaryPrimitives.WriteUInt64LittleEndian(buffer.AsSpan(16), 2);
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(24), 0x81A4);
        BinaryPrimitives.WriteInt64LittleEndian(buffer.AsSpan(48), 5000);
        BinaryPrimitives.WriteInt64LittleEndian(buffer.AsSpan(56), 4096);
        BinaryPrimitives.WriteInt64LittleEndian(buffer.AsSpan(64), 16);
        BinaryPrimitives.WriteInt64LittleEndian(buffer.AsSpan(88), 1_700_000_000);
        BinaryPrimitives.WriteInt64LittleEndian(buffer.AsSpan(96), 5);

        UnixFileStatus status = StatLayout.LinuxX64.Decode(buffer);

        Assert.AreEqual(new UnixFileStatus(0x0000_0001_0000_0830, 30927, 2, 5000, 16) { Mode = 0x81A4, ModificationSeconds = 1_700_000_000, ModificationNanoseconds = 5 }, status);
        Assert.IsTrue(status.IsRegularFile);
        Assert.IsFalse(status.IsCompressed);
        Assert.AreEqual(8192, status.DiskUsage);
    }

    [TestMethod]
    public void Decode_LinuxGeneric64Structure_ReadsAFourByteLinkCountAfterTheMode()
    {
        // The kernel's generic struct stat (Arm64): st_dev@0, st_ino@8, st_mode@16 (4), st_nlink@20 (4), ..., st_size@48, st_blksize@56 (4), st_blocks@64.
        byte[] buffer = new byte[128];
        BinaryPrimitives.WriteUInt64LittleEndian(buffer.AsSpan(0), 66306);
        BinaryPrimitives.WriteUInt64LittleEndian(buffer.AsSpan(8), 12);
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(16), 0x41ED);
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(20), 3);
        BinaryPrimitives.WriteInt64LittleEndian(buffer.AsSpan(48), 12288);
        BinaryPrimitives.WriteInt32LittleEndian(buffer.AsSpan(56), 4096);
        BinaryPrimitives.WriteInt64LittleEndian(buffer.AsSpan(64), 24);
        BinaryPrimitives.WriteInt64LittleEndian(buffer.AsSpan(88), -1);
        BinaryPrimitives.WriteInt64LittleEndian(buffer.AsSpan(96), 6);

        UnixFileStatus status = StatLayout.LinuxGeneric64.Decode(buffer);

        Assert.AreEqual(new UnixFileStatus(66306, 12, 3, 12288, 24) { Mode = 0x41ED, ModificationSeconds = -1, ModificationNanoseconds = 6 }, status);
        Assert.IsFalse(status.IsRegularFile);
    }

    [TestMethod]
    public void Decode_MacStructure_ReadsAFourByteDeviceAndATwoByteLinkCount()
    {
        // macOS's 64-bit inode struct stat: st_dev@0 (4), st_mode@4 (2), st_nlink@6 (2), st_ino@8 (8), ..., st_mtimespec@48, ..., st_size@96, st_blocks@104, st_blksize@112 (4), st_flags@116 (4).
        byte[] buffer = new byte[144];
        BinaryPrimitives.WriteInt32LittleEndian(buffer.AsSpan(0), unchecked((int)0x9000_0010));
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(4), 0x81A4);
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(6), 2);
        BinaryPrimitives.WriteUInt64LittleEndian(buffer.AsSpan(8), 0x1_0000_0001);
        BinaryPrimitives.WriteInt64LittleEndian(buffer.AsSpan(48), 1_700_000_001);
        BinaryPrimitives.WriteInt64LittleEndian(buffer.AsSpan(56), 7);
        BinaryPrimitives.WriteInt64LittleEndian(buffer.AsSpan(96), 1_000_000);
        BinaryPrimitives.WriteInt64LittleEndian(buffer.AsSpan(104), 0);
        BinaryPrimitives.WriteInt32LittleEndian(buffer.AsSpan(112), 4096);
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(116), 0x20);

        UnixFileStatus expected = new(0x9000_0010, 0x1_0000_0001, 2, 1_000_000, 0) { Mode = 0x81A4, Flags = 0x20, ModificationSeconds = 1_700_000_001, ModificationNanoseconds = 7 };
        Assert.IsTrue(expected.IsCompressed);
        Assert.AreEqual(expected, StatLayout.MacArm64.Decode(buffer));
        Assert.AreEqual(expected, StatLayout.MacX64.Decode(buffer));
    }

    [TestMethod]
    public void Layouts_EachOne_FitsTheBufferTheReaderFills()
    {
        StatLayout[] layouts = [StatLayout.LinuxX64, StatLayout.LinuxGeneric64, StatLayout.MacArm64, StatLayout.MacX64];

        Assert.IsTrue(layouts.All(layout => layout.BlocksOffset + 8 <= StatLayout.BufferLength && layout.SizeOffset + 8 <= StatLayout.BufferLength));
        CollectionAssert.AreEqual(new[] { "linux-x64", "linux-generic64", "osx-arm64", "osx-x64" }, layouts.Select(layout => layout.Name).ToArray());
    }
}
