namespace Snip.Eza.Metadata.UnitTests;

[TestClass]
public sealed class OwnershipFormatterTests
{
    private static readonly EntryMetadata LinuxFile = new(EntryKind.File, 2)
    {
        LinkCount = 2,
        Inode = 19,
        UserId = 1000,
        UserName = "stewart",
        GroupId = 1001,
        GroupName = "docker",
    };

    private static readonly EntryMetadata WindowsFile = new(EntryKind.File, 2) { WindowsAttributes = FileAttributes.Archive };

    [TestMethod]
    public void FormatLinksAndInode_OnLinux_AreTheNumbers()
    {
        Assert.AreEqual("2", OwnershipFormatter.FormatLinks(LinuxFile));
        Assert.AreEqual("19", OwnershipFormatter.FormatInode(LinuxFile));
    }

    [TestMethod]
    public void FormatUserAndGroup_OnLinux_AreNamesOrNumericIds()
    {
        Assert.AreEqual("stewart", OwnershipFormatter.FormatUser(LinuxFile, numeric: false));
        Assert.AreEqual("docker", OwnershipFormatter.FormatGroup(LinuxFile, numeric: false));
        Assert.AreEqual("1000", OwnershipFormatter.FormatUser(LinuxFile, numeric: true));
        Assert.AreEqual("1001", OwnershipFormatter.FormatGroup(LinuxFile, numeric: true));
    }

    [TestMethod]
    public void FormatUser_OnLinuxWithANamelessId_IsTheId()
    {
        EntryMetadata entry = LinuxFile with { UserName = null };

        string text = OwnershipFormatter.FormatUser(entry, numeric: false);

        Assert.AreEqual("1000", text);
    }

    [TestMethod]
    public void Formatters_OnWindows_AreHyphens()
    {
        Assert.AreEqual("-", OwnershipFormatter.FormatLinks(WindowsFile));
        Assert.AreEqual("-", OwnershipFormatter.FormatInode(WindowsFile));
        Assert.AreEqual("-", OwnershipFormatter.FormatUser(WindowsFile, numeric: false));
        Assert.AreEqual("-", OwnershipFormatter.FormatGroup(WindowsFile, numeric: true));
    }
}
