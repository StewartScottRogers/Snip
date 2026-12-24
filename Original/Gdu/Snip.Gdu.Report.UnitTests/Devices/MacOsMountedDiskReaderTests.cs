using System.Buffers.Binary;
using System.Text;

namespace Snip.Gdu.Report.Devices;

/// <summary>macOS's rules, from gdu's source: nothing here was measured on macOS.</summary>
[TestClass]
public sealed class MacOsMountedDiskReaderTests
{
    [TestMethod]
    public void Read_ListsDevicesAndZfsAlone()
    {
        MountEntry[] mounts =
        [
            new("/dev/disk9s1", "/", "apfs"),
            new("devfs", "/dev", "devfs"),
            new("host.example:/export", "/Volumes/export", "nfs"),
            new("pool/home", "/Volumes/snap/pool", "zfs"),
        ];

        MountedDiskList list = new MacOsMountedDiskReader(() => mounts, _ => new DiskCapacityReading(new DiskCapacity(10, 4), null)).Read(CancellationToken.None);

        Assert.IsNull(list.Error);
        CollectionAssert.AreEqual(
            new MountedDisk[] { new("/dev/disk9s1", "/", new DiskCapacity(10, 4)), new("pool/home", "/Volumes/snap/pool", new DiskCapacity(10, 4)) },
            list.Disks.ToArray());
    }

    /// <summary>What is mounted below / is reached below the Data volume too.</summary>
    [TestMethod]
    [DataRow("/", "/Volumes/a /System/Volumes/Data")]
    [DataRow("/System/Volumes/Data", "/System/Volumes/Data/Volumes/a")]
    [DataRow("/Volumes/a", "")]
    public void OtherMountPointsBelow_ADisk_AreTheMountsBelowIt(string mountPoint, string expected)
    {
        MountEntry[] mounts =
        [
            new("/dev/disk9s1", "/", "apfs"), new("/dev/disk8s1", "/Volumes/a", "apfs"), new("/dev/disk9s5", "/System/Volumes/Data", "apfs"),
        ];

        IReadOnlyList<string> below = new MacOsMountedDiskReader(() => mounts, _ => default).OtherMountPointsBelow(mountPoint, [], _ => 7);

        Assert.AreEqual(expected, string.Join(' ', below));
    }

    [TestMethod]
    public void Decode_FilledEntries_ReadsEachMountsNames()
    {
        byte[] entries = new byte[2 * MacOsMountList.EntryLength];
        WriteEntry(entries, "/dev/disk9s1", "/", "apfs");
        WriteEntry(entries.AsSpan(MacOsMountList.EntryLength), "devfs", "/dev", "a-type-of-16-byt");

        CollectionAssert.AreEqual(
            new MountEntry[] { new("/dev/disk9s1", "/", "apfs"), new("devfs", "/dev", "a-type-of-16-byt") },
            MacOsMountList.Decode(entries).ToArray());
        Assert.IsEmpty(MacOsMountList.Decode([]));
    }

    [TestMethod]
    public void FromStatFs_ReadsEachPlatformsLayout()
    {
        byte[] linux = new byte[DiskCapacity.StatFsBufferLength];
        BinaryPrimitives.WriteInt64LittleEndian(linux.AsSpan(8), 4096);
        WriteCounts(linux.AsSpan(16));
        byte[] macOs = new byte[DiskCapacity.StatFsBufferLength];
        BinaryPrimitives.WriteUInt32LittleEndian(macOs, 4096);
        BinaryPrimitives.WriteUInt32LittleEndian(macOs.AsSpan(4), 1048576);
        WriteCounts(macOs.AsSpan(8));

        Assert.AreEqual(new DiskCapacity(409600, 81920), DiskCapacity.FromLinuxStatFs(linux));
        Assert.AreEqual(new DiskCapacity(409600, 81920), DiskCapacity.FromMacOsStatFs(macOs));
        Assert.AreEqual(327680L, DiskCapacity.FromMacOsStatFs(macOs).Used);
    }

    // 100 blocks, 30 of them free, 20 of those for a user without privileges.
    private static void WriteCounts(Span<byte> counts)
    {
        BinaryPrimitives.WriteInt64LittleEndian(counts, 100);
        BinaryPrimitives.WriteInt64LittleEndian(counts[8..], 30);
        BinaryPrimitives.WriteInt64LittleEndian(counts[16..], 20);
    }

    private static void WriteEntry(Span<byte> entry, string device, string mountPoint, string type)
    {
        Encoding.UTF8.GetBytes(type, entry[72..]);
        Encoding.UTF8.GetBytes(mountPoint, entry[88..]);
        Encoding.UTF8.GetBytes(device, entry[1112..]);
    }
}
