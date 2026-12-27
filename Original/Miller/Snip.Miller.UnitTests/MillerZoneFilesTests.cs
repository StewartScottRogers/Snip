using System.Buffers.Binary;

namespace Snip.Miller;

[TestClass]
public sealed class MillerZoneFilesTests
{
    private static readonly byte[] Zone = TzifFixture.Kolkata;

    [TestMethod]
    [DataRow("")]
    [DataRow("/Asia/Kolkata")]
    [DataRow(@"\Asia")]
    [DataRow("Asia/../../secret")]
    [DataRow("Asia\0")]
    [DataRow("C:/Windows")]
    [DataRow("Asia/Kolkata:stream")]
    public void IsZoneName_NameThatCouldLeaveADatabase_IsNot(string name)
    {
        Assert.IsFalse(new MillerZoneFiles(onWindows: false).IsZoneName(name));
    }

    [TestMethod]
    [DataRow("NUL")]
    [DataRow("nul.txt")]
    [DataRow("Asia/CON")]
    [DataRow(@"Asia\com1 ")]
    [DataRow("LPT\u00b9/Kolkata")]
    public void IsZoneName_DeviceName_IsNotOneOnWindowsOnly(string name)
    {
        Assert.IsFalse(new MillerZoneFiles(onWindows: true).IsZoneName(name));
        Assert.IsTrue(new MillerZoneFiles(onWindows: false).IsZoneName(name));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("/")]
    [DataRow(@"\")]
    public void Read_Folder_GivesTheZonesFile(string suffix)
    {
        using ZoneFolder folder = new();
        folder.Add("Asia/Kolkata", Zone);

        // A trailing separator, which on another platform than Windows may be part of a name, is dropped before the name is added.
        CollectionAssert.AreEqual(Zone, new MillerZoneFiles(true).Read(folder.Root + suffix, "Asia/Kolkata"));
    }

    [TestMethod]
    [DataRow("Asia/Nowhere")]
    [DataRow("Asia")]
    [DataRow("Empty")]
    [DataRow("Asia/Kolkata/more")]
    [DataRow("../Asia/Kolkata")]
    public void Read_NoSuchZoneFile_GivesNothing(string name)
    {
        using ZoneFolder folder = new();
        folder.Add("Asia/Kolkata", Zone);
        folder.Add("Empty", []);

        Assert.IsNull(new MillerZoneFiles(true).Read(folder.Root, name));
    }

    [TestMethod]
    public void Read_FileOverTheLargestLength_IsNotRead()
    {
        using ZoneFolder folder = new();
        using (FileStream file = File.Create(Path.Combine(folder.Root, "Big")))
        {
            file.SetLength(MillerZoneFiles.LargestFileLength + 1);
        }

        Assert.IsNull(new MillerZoneFiles(true).Read(folder.Root, "Big"));
    }

    [TestMethod]
    [DataRow(@"\\server\share")]
    [DataRow("//server/share")]
    [DataRow(@"\\.\pipe")]
    [DataRow(@"\/server")]
    [DataRow(@"\\server\zones.zip")]
    [DataRow("NUL")]
    public void Read_DatabaseOnTheNetworkOrADevice_IsNotOpened(string database)
    {
        Assert.IsNull(new MillerZoneFiles(true).Read(database, "Asia/Kolkata"));
    }

    [TestMethod]
    public void Read_DatabaseThatIsNoPath_GivesNothing()
    {
        Assert.IsNull(new MillerZoneFiles(false).Read("a\0b", "Asia/Kolkata"));
    }

    [TestMethod]
    public void Read_StoredZipEntry_GivesItsData()
    {
        using ZoneFolder folder = new();
        string zip = folder.Add("zoneinfo.zip", ZipFixture.Stored(("Asia/Tokyo", [1, 2]), ("Asia/Kolkata", Zone)));

        CollectionAssert.AreEqual(Zone, new MillerZoneFiles(true).Read(zip, "Asia/Kolkata"));
        Assert.IsNull(new MillerZoneFiles(true).Read(zip, "asia/kolkata"));
        Assert.IsNull(new MillerZoneFiles(true).Read(zip, "Asia/Nowhere"));
        Assert.IsNull(new MillerZoneFiles(true).Read(folder.Root + "/missing.zip", "Asia/Kolkata"));
    }

    // Offsets into a zip of the one entry "Z" with four bytes: the local header is at 0, the directory at 35, the end record at 82.
    [TestMethod]
    [DataRow(82, 0, DisplayName = "no end record")]
    [DataRow(82 + 12, 0x7fffffff, DisplayName = "directory too long")]
    [DataRow(82 + 16, 0x7fffffff, DisplayName = "directory past the end")]
    [DataRow(82 + 10, 0, DisplayName = "no entries")]
    [DataRow(35, 0, DisplayName = "no directory entry")]
    [DataRow(35 + 28, 0x0000ffff, DisplayName = "entry name past the directory")]
    [DataRow(35 + 10, 8, DisplayName = "compressed")]
    [DataRow(35 + 24, 0x7fffffff, DisplayName = "data too long")]
    [DataRow(35 + 42, 0x7fffffff, DisplayName = "local header past the end")]
    [DataRow(0, 0, DisplayName = "no local header")]
    [DataRow(8, 8, DisplayName = "local header says compressed")]
    [DataRow(26, 2, DisplayName = "local header names another length")]
    [DataRow(30, 0x41414141, DisplayName = "local header names another entry")]
    public void Read_DamagedZip_GivesNothing(int at, int value)
    {
        byte[] bytes = ZipFixture.Stored(("Z", [1, 2, 3, 4]));
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(at), value);
        using ZoneFolder folder = new();

        Assert.IsNull(new MillerZoneFiles(true).Read(folder.Add("z.zip", bytes), "Z"));
    }

    [TestMethod]
    public void Read_ZipThatCountsMoreEntriesThanItHolds_GivesNothingForOneItLacks()
    {
        byte[] bytes = ZipFixture.Stored(("Z", [1, 2, 3, 4]));
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(82 + 10), 2);
        using ZoneFolder folder = new();

        Assert.IsNull(new MillerZoneFiles(true).Read(folder.Add("z.zip", bytes), "Y"));
    }

    [TestMethod]
    public void Read_DatabaseOfOneCharacterThatDoesNotExist_GivesNothing()
    {
        Assert.IsNull(new MillerZoneFiles(true).Read("q", "Asia/Kolkata"));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(10)]
    public void Read_FileThatIsNoZip_GivesNothing(int length)
    {
        using ZoneFolder folder = new();

        Assert.IsNull(new MillerZoneFiles(true).Read(folder.Add("z.zip", new byte[length]), "Z"));
    }

    [TestMethod]
    public void Read_Link_IsFollowedToItsFile()
    {
        using ZoneFolder folder = new();
        string real = folder.Add("real", Zone);
        string link = folder.Add("link", [0]);
        MillerZoneFiles files = new(false, path => path == link ? "real" : null);

        CollectionAssert.AreEqual(Zone, files.Read(folder.Root, "link"), real);
    }

    [TestMethod]
    [DataRow(@"\\server\share\zone")]
    [DataRow("link")]
    public void Read_LinkToTheNetworkOrInACircle_GivesNothing(string target)
    {
        using ZoneFolder folder = new();
        string link = folder.Add("link", Zone);

        Assert.IsNull(new MillerZoneFiles(false, path => path == link ? target : null).Read(folder.Root, "link"));
    }
}
