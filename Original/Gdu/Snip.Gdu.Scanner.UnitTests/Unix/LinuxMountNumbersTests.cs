namespace Snip.Gdu.Scanner.Unix;

[TestClass]
public sealed class LinuxMountNumbersTests
{
    [TestMethod]
    public void Read_Table_GivesEachMountPointsDeviceTheLaterLineCovering()
    {
        string table = Path.GetTempFileName();
        try
        {
            File.WriteAllText(
                table,
                "342 462 0:89 / /mnt/b rw - btrfs /dev/loop2 rw\n"
                + "343 342 8:1 /top /mnt/b/with\\040space rw - ext4 /dev/sda1 rw\n"
                + "344 342 0:92 / /mnt/b rw - tmpfs none rw\n"
                + "345 342 none / /mnt/c rw - tmpfs none rw\n"
                + "short line\n");

            IReadOnlyDictionary<string, ulong> numbers = LinuxMountNumbers.Read(table);

            Assert.HasCount(2, numbers);
            Assert.AreEqual(92UL, numbers["/mnt/b"]);
            Assert.AreEqual(2049UL, numbers["/mnt/b/with space"]);
        }
        finally
        {
            File.Delete(table);
        }
    }

    [TestMethod]
    public void Read_NoSuchTable_GivesNone() =>
        Assert.IsEmpty(LinuxMountNumbers.Read(Path.Join(Path.GetTempPath(), Path.GetRandomFileName(), "mountinfo")));

    [TestMethod]
    [DataRow("0:89", 89UL)]
    [DataRow("259:1048575", 0xFFF103FFUL)]
    [DataRow("4096:0", 0x100000000000UL)]
    public void NumberOf_MajorAndMinor_IsGosMkdev(string field, ulong number) => Assert.AreEqual(number, LinuxMountNumbers.NumberOf(field));

    [TestMethod]
    [DataRow("8")]
    [DataRow("a:1")]
    [DataRow("1:b")]
    public void NumberOf_NoDeviceNumber_IsNull(string field) => Assert.IsNull(LinuxMountNumbers.NumberOf(field));
}
