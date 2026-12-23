namespace Snip.Bat;

/// <summary>The disk reads, over a temporary directory. The texts are the Rust <c>io::Error</c> texts bat 0.27.0
/// printed on Windows (measured) and the Linux and macOS texts for the same errors.</summary>
[TestClass]
public sealed class DiskBatFilesTests
{
    [TestMethod]
    [DataRow(true, "'{0}': Access is denied. (os error 5)")]
    [DataRow(false, "'{0}' is a directory.")]
    public void Read_Directory_GivesThePlatformsError(bool windows, string expected)
    {
        string directory = Directory.CreateTempSubdirectory("snip-view-").FullName;
        try
        {
            BatFileContents contents = new DiskBatFiles(windows).Read(directory);

            Assert.AreEqual(new BatFileContents(null, string.Format(System.Globalization.CultureInfo.InvariantCulture, expected, directory)), contents);
        }
        finally
        {
            Directory.Delete(directory);
        }
    }

    [TestMethod]
    [DataRow(true, "missing.txt", "The system cannot find the file specified. (os error 2)")]
    [DataRow(false, "missing.txt", "No such file or directory (os error 2)")]
    [DataRow(true, "no-folder/missing.txt", "The system cannot find the path specified. (os error 3)")]
    [DataRow(false, "no-folder/missing.txt", "No such file or directory (os error 2)")]
    public void Read_MissingFile_GivesThePlatformsError(bool windows, string name, string expected)
    {
        string directory = Directory.CreateTempSubdirectory("snip-view-").FullName;
        try
        {
            string path = Path.Combine(directory, name);

            BatFileContents contents = new DiskBatFiles(windows).Read(path);

            Assert.AreEqual(new BatFileContents(null, $"'{path}': {expected}"), contents);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [TestMethod]
    public void Read_NameWithControlCharacters_ReportsItWithThemVisible()
    {
        DiskBatFiles files = new(false, _ => throw new FileNotFoundException());

        Assert.AreEqual(new BatFileContents(null, "'n^[[31mx^G': No such file or directory (os error 2)"), files.Read("n\u001b[31mx\u0007"));
    }

    [TestMethod]
    public void ReadAndSize_File_GiveItsBytesAndLength()
    {
        string directory = Directory.CreateTempSubdirectory("snip-view-").FullName;
        try
        {
            string path = Path.Combine(directory, "a.txt");
            File.WriteAllBytes(path, "a\nb\n"u8.ToArray());
            DiskBatFiles files = new(false);

            BatFileContents contents = files.Read(path);

            CollectionAssert.AreEqual("a\nb\n"u8.ToArray(), contents.Bytes);
            Assert.IsNull(contents.Error);
            Assert.IsTrue(files.Exists(path));
            Assert.IsTrue(files.Exists(directory));
            Assert.IsFalse(files.Exists(Path.Combine(directory, "missing.txt")));
            Assert.AreEqual(4L, files.Size(path));
            Assert.IsNull(files.Size(Path.Combine(directory, "missing.txt")));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [TestMethod]
    [DataRow(true, "Access is denied. (os error 5)")]
    [DataRow(false, "Permission denied (os error 13)")]
    public void OperatingSystemText_AccessRefused_GivesThePlatformsText(bool windows, string expected)
    {
        Assert.AreEqual(expected, new DiskBatFiles(windows).OperatingSystemText(new UnauthorizedAccessException()));
    }

    [TestMethod]
    public void Read_ReadRefused_GivesTheAccessText()
    {
        BatFileContents contents = new DiskBatFiles(false, _ => throw new UnauthorizedAccessException()).Read("no-such-directory-here/a.txt");

        Assert.AreEqual(new BatFileContents(null, "'no-such-directory-here/a.txt': Permission denied (os error 13)"), contents);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void OperatingSystemText_OtherError_GivesItsMessage(bool windows)
    {
        Assert.AreEqual("disk on fire", new DiskBatFiles(windows).OperatingSystemText(new IOException("disk on fire")));
    }
}
