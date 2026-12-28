namespace Snip.Eza.Metadata.UnitTests;

/// <summary>Pins what <c>-X</c>/<c>--dereference</c> and <c>--total-size</c> make eza 0.23.5 show of an entry.</summary>
[TestClass]
public sealed class EntryMetadataTests
{
    private static readonly DateTimeOffset LinkTime = new(2020, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset TargetTime = new(2024, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static readonly EntryMetadata LinuxLink = new(EntryKind.Symlink, 9)
    {
        Modified = LinkTime,
        UnixMode = (UnixFileMode)511,
        LinkCount = 1,
        Inode = 7,
        AllocatedBytes = 0,
        UserId = 0,
        UserName = "root",
    };

    private static readonly EntryMetadata LinuxFile = new(EntryKind.File, 5000)
    {
        Modified = TargetTime,
        UnixMode = (UnixFileMode)420,
        LinkCount = 3,
        Inode = 8,
        AllocatedBytes = 8192,
        UserId = 1000,
        UserName = "alice",
        GroupId = 1000,
        GroupName = "alice",
    };

    [TestMethod]
    public void ShownByTarget_OnLinux_TakesAllButTheKindLengthLinksAndInode()
    {
        EntryMetadata shown = LinuxLink.ShownByTarget(LinuxFile);

        Assert.AreEqual(EntryKind.Symlink, shown.Kind);
        Assert.AreEqual(9L, shown.Length, "-s size sorts by the link's own length.");
        Assert.AreEqual(1L, shown.LinkCount);
        Assert.AreEqual(7UL, shown.Inode);
        Assert.AreEqual(TargetTime, shown.Modified);
        Assert.AreEqual((UnixFileMode)420, shown.UnixMode);
        Assert.AreEqual("alice", shown.UserName);
        Assert.AreEqual("alice", shown.GroupName);
        Assert.AreEqual(5000L, shown.ShownBytes);
        Assert.AreEqual(8192L, shown.ShownBlocks);
        Assert.IsFalse(shown.IsBrokenLink);
    }

    [TestMethod]
    public void ShownByTarget_LinkToADirectory_ShowsNoSize()
    {
        EntryMetadata shown = LinuxLink.ShownByTarget(new EntryMetadata(EntryKind.Directory, 4096) { AllocatedBytes = 4096 });

        Assert.IsNull(shown.ShownBytes);
        Assert.IsNull(shown.ShownBlocks);
    }

    [TestMethod]
    public void ShownByTarget_BrokenLinkOnLinux_ShowsNoneOfTheTargetsFacts()
    {
        EntryMetadata shown = LinuxLink.ShownByTarget(null);

        Assert.IsTrue(shown.IsBrokenLink);
        Assert.IsNull(shown.Modified);
        Assert.IsNull(shown.UnixMode);
        Assert.IsNull(shown.UserId);
        Assert.IsNull(shown.ShownBytes);
        Assert.IsNull(shown.ShownBlocks);
        Assert.AreEqual(7UL, shown.Inode);
    }

    [TestMethod]
    public void ShownByTarget_OnWindows_TakesTheTimesOnly()
    {
        EntryMetadata link = new(EntryKind.Symlink, 0) { WindowsAttributes = FileAttributes.ReparsePoint, Modified = LinkTime };
        EntryMetadata target = new(EntryKind.File, 5000) { WindowsAttributes = FileAttributes.Archive, Modified = TargetTime };

        EntryMetadata shown = link.ShownByTarget(target);

        Assert.AreEqual(TargetTime, shown.Modified);
        Assert.AreEqual(FileAttributes.ReparsePoint, shown.WindowsAttributes);
        Assert.AreEqual(0L, shown.ShownBytes);
    }

    [TestMethod]
    public void ShownBytes_WithoutATarget_AreAFilesOwnAndADirectorysTotals()
    {
        EntryMetadata directory = new(EntryKind.Directory, 12) { AllocatedBytes = 4096 };

        Assert.AreEqual(5000L, LinuxFile.ShownBytes);
        Assert.AreEqual(8192L, LinuxFile.ShownBlocks);
        Assert.IsNull(LinuxLink.ShownBytes);
        Assert.IsNull(directory.ShownBytes);
        Assert.IsNull(directory.ShownBlocks);
        Assert.AreEqual(12L, (directory with { HoldsTotals = true }).ShownBytes);
        Assert.AreEqual(4096L, (directory with { HoldsTotals = true }).ShownBlocks);
    }

    [TestMethod]
    public void FormatSizeAndBlocks_ShowTheTargetTheTotalOrADash()
    {
        EntryMetadata device = LinuxLink.ShownByTarget(new EntryMetadata(EntryKind.CharacterDevice, 0) { DeviceMajor = 1, DeviceMinor = 3 });

        Assert.AreEqual("5.0k", EntrySizeFormatter.FormatSize(LinuxLink.ShownByTarget(LinuxFile), SizeFormat.Decimal, groupsDigits: true));
        Assert.AreEqual("8.2k", EntrySizeFormatter.FormatBlocks(LinuxLink.ShownByTarget(LinuxFile), SizeFormat.Decimal, groupsDigits: true));
        Assert.AreEqual("1,3", EntrySizeFormatter.FormatSize(device, SizeFormat.Decimal, groupsDigits: true));
        Assert.AreEqual("-", EntrySizeFormatter.FormatBlocks(device, SizeFormat.Decimal, groupsDigits: true));
        Assert.AreEqual("0", EntrySizeFormatter.FormatSize(new EntryMetadata(EntryKind.Directory, 0) { HoldsTotals = true }, SizeFormat.Decimal, groupsDigits: true));
    }

    [TestMethod]
    [DataRow("alice", "alice", false, ":")]
    [DataRow("alice", "alice", true, ":")]
    [DataRow("alice", "devs", false, "devs")]
    [DataRow(null, null, false, "1000")]
    public void FormatGroup_Smart_IsAColonForTheUsersOwnName(string? user, string? group, bool numeric, string expected)
    {
        EntryMetadata entry = LinuxFile with { UserName = user, GroupName = group };

        Assert.AreEqual(expected, OwnershipFormatter.FormatGroup(entry, numeric, smart: true));
    }
}
