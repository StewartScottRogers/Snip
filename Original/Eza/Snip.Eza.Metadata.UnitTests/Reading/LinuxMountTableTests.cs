using Snip.Eza.Metadata.Reading;

namespace Snip.Eza.Metadata.UnitTests.Reading;

[TestClass]
public sealed class LinuxMountTableTests
{
    [TestMethod]
    public void Parse_Table_GivesEachMountWithItsEscapesDecoded()
    {
        const string Table = "/dev/sda1 / ext4 rw,relatime 0 0\nmy\\040src /mnt/a\\040b\\134c tmpfs rw 0 0\nshort line\n";

        IReadOnlyList<MountPoint> mounts = LinuxMountTable.Parse(Table);

        CollectionAssert.AreEqual(
            new MountPoint[] { new("/", "/dev/sda1", "ext4"), new("/mnt/a b\\c", "my src", "tmpfs") },
            mounts.ToArray());
    }
}
