using Snip.Eza.Metadata.Reading;

namespace Snip.Eza.Metadata.UnitTests.Reading;

[TestClass]
public sealed class UnixEntryMetadataBuilderTests
{
    private static readonly DateTimeOffset Modified = new(2024, 1, 2, 3, 4, 5, TimeSpan.Zero);
    private static readonly DateTimeOffset Accessed = new(2024, 2, 3, 4, 5, 6, TimeSpan.Zero);
    private static readonly DateTimeOffset Changed = new(2024, 3, 4, 5, 6, 7, TimeSpan.Zero);
    private static readonly DateTimeOffset Created = new(2023, 4, 5, 6, 7, 8, TimeSpan.Zero);

    [TestMethod]
    public void Build_RegularFile_FillsEveryUnixField()
    {
        UnixRawStatus status = new(0x81A4, 501, 20, 1234, 987654, 0)
        {
            Modified = Modified,
            Accessed = Accessed,
            Changed = Changed,
            Created = Created,
            LinkCount = 2,
            Blocks = 8,
        };

        EntryMetadata metadata = UnixEntryMetadataBuilder.Build(status, new FakeAccountNames(), isMacOs: false);

        Assert.AreEqual(EntryKind.File, metadata.Kind);
        Assert.AreEqual(1234L, metadata.Length);
        Assert.AreEqual(Modified, metadata.Modified);
        Assert.AreEqual(Accessed, metadata.Accessed);
        Assert.AreEqual(Changed, metadata.Changed);
        Assert.AreEqual(Created, metadata.Created);
        Assert.AreEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead, metadata.UnixMode);
        Assert.AreEqual(2L, metadata.LinkCount);
        Assert.AreEqual(987654UL, metadata.Inode);
        Assert.AreEqual(4096L, metadata.AllocatedBytes);
        Assert.AreEqual(501L, metadata.UserId);
        Assert.AreEqual("stewart", metadata.UserName);
        Assert.AreEqual(20L, metadata.GroupId);
        Assert.AreEqual("staff", metadata.GroupName);
        Assert.IsNull(metadata.WindowsAttributes);
        Assert.AreEqual(0, metadata.DeviceMajor);
        Assert.AreEqual(0, metadata.DeviceMinor);
    }

    [TestMethod]
    public void Build_UnnamedOwnersAndUnknownLayout_LeavesNamesLinksAndBlocksNull()
    {
        EntryMetadata metadata = UnixEntryMetadataBuilder.Build(new UnixRawStatus(0x81ED, 1000, 1000, 0, 1, 0), new FakeAccountNames(), isMacOs: false);

        Assert.IsNull(metadata.UserName);
        Assert.IsNull(metadata.GroupName);
        Assert.IsNull(metadata.LinkCount);
        Assert.IsNull(metadata.AllocatedBytes);
        Assert.IsNull(metadata.Created);
    }

    [TestMethod]
    public void Build_SpecialBits_KeepsSetUserIdSetGroupIdAndSticky()
    {
        EntryMetadata metadata = UnixEntryMetadataBuilder.Build(new UnixRawStatus(0x4FFF, 0, 0, 0, 1, 0), new FakeAccountNames(), isMacOs: false);

        Assert.AreEqual((UnixFileMode)0xFFF, metadata.UnixMode);
        Assert.IsTrue(metadata.UnixMode!.Value.HasFlag(UnixFileMode.SetUser | UnixFileMode.SetGroup | UnixFileMode.StickyBit));
    }

    [TestMethod]
    [DataRow(0x8000, EntryKind.File)]
    [DataRow(0x4000, EntryKind.Directory)]
    [DataRow(0xA000, EntryKind.Symlink)]
    [DataRow(0x1000, EntryKind.Pipe)]
    [DataRow(0xC000, EntryKind.Socket)]
    [DataRow(0x2000, EntryKind.CharacterDevice)]
    [DataRow(0x6000, EntryKind.BlockDevice)]
    public void Build_FileTypeBits_PickTheKind(int typeBits, EntryKind expected)
    {
        EntryMetadata metadata = UnixEntryMetadataBuilder.Build(new UnixRawStatus(typeBits | 0x1A4, 0, 0, 0, 1, 0), new FakeAccountNames(), isMacOs: false);

        Assert.AreEqual(expected, metadata.Kind);
    }

    [TestMethod]
    public void Build_LinuxCharacterDevice_SplitsTheDeviceNumber()
    {
        // /dev/tty on Linux: major 5, minor 0; /dev/sda1 style numbers above 255 use the high bits.
        ulong device = (5UL << 8) | 0x34UL | (0x12UL << 20);

        EntryMetadata metadata = UnixEntryMetadataBuilder.Build(new UnixRawStatus(0x21B6, 0, 0, 0, 1, device), new FakeAccountNames(), isMacOs: false);

        Assert.AreEqual(5, metadata.DeviceMajor);
        Assert.AreEqual(0x1234, metadata.DeviceMinor);
    }

    [TestMethod]
    public void Build_MacOsBlockDevice_SplitsTheDeviceNumber()
    {
        ulong device = (1UL << 24) | 0x000203UL;

        EntryMetadata metadata = UnixEntryMetadataBuilder.Build(new UnixRawStatus(0x61A0, 0, 0, 0, 1, device), new FakeAccountNames(), isMacOs: true);

        Assert.AreEqual(1, metadata.DeviceMajor);
        Assert.AreEqual(0x203, metadata.DeviceMinor);
    }

    [TestMethod]
    public void Build_RegularFileWithDeviceNumber_LeavesMajorAndMinorZero()
    {
        EntryMetadata metadata = UnixEntryMetadataBuilder.Build(new UnixRawStatus(0x81A4, 0, 0, 0, 1, 0x0503), new FakeAccountNames(), isMacOs: true);

        Assert.AreEqual(0, metadata.DeviceMajor);
        Assert.AreEqual(0, metadata.DeviceMinor);
    }

    [TestMethod]
    public void LinuxDevice_LargeMajorAndMinor_UsesTheHighBits()
    {
        // glibc's makedev(0x12ABC, 0x12345).
        ulong device = (0x12000UL << 32) | (0xABCUL << 8) | (0x12300UL << 12) | 0x45UL;

        (int major, int minor) = UnixEntryMetadataBuilder.LinuxDevice(device);

        Assert.AreEqual(0x12ABC, major);
        Assert.AreEqual(0x12345, minor);
    }
}
