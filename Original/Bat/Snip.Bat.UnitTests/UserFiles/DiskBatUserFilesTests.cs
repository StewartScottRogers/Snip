using Snip.SideEffects;

namespace Snip.Bat.UserFiles;

/// <summary>bat's config file and cache on the disk, over a temporary directory. Windows' error texts are those bat printed there.</summary>
[TestClass]
public sealed class DiskBatUserFilesTests
{
    private static readonly DiskBatUserFiles Files = new(OperatingSystem.IsWindows());

    [TestMethod]
    public void WriteThenRead_File_GivesTheTextWithoutAByteOrderMark()
    {
        InDirectory(directory =>
        {
            string path = Path.Combine(directory, "config");

            Assert.IsNull(Files.Write(path, "é longer\n"));
            Assert.IsNull(Files.Write(path, "é\n"));

            CollectionAssert.AreEqual("é\n"u8.ToArray(), Files.Read(path).Bytes);
            Assert.IsTrue(Files.Exists(path) && Files.IsFile(path));
            Assert.IsTrue(Files.Exists(directory) && !Files.IsFile(directory));
        });
    }

    [TestMethod]
    [DataRow(true, "The system cannot find the file specified. (os error 2)")]
    [DataRow(false, "No such file or directory (os error 2)")]
    public void Read_NoFile_GivesTheSystemsError(bool windows, string expected)
    {
        InDirectory(directory => Assert.AreEqual(new BatFileContents(null, expected), new DiskBatUserFiles(windows).Read(Path.Combine(directory, "config"))));
    }

    [TestMethod]
    [DataRow(true, "Access is denied. (os error 5)")]
    [DataRow(false, "Is a directory (os error 21)")]
    public void ReadWriteDeleteFile_Directory_GiveTheSystemsErrorAndLeaveIt(bool windows, string expected)
    {
        InDirectory(directory =>
        {
            DiskBatUserFiles files = new(windows);
            string path = Directory.CreateDirectory(Path.Combine(directory, "themes.bin")).FullName;

            Assert.AreEqual(expected, files.Read(path).Error);
            Assert.AreEqual(expected, files.Write(path, "x"));
            Assert.AreEqual(expected, files.DeleteFile(path));
            Assert.IsTrue(Directory.Exists(path));
        });
    }

    [TestMethod]
    public void List_Directory_GivesItsFilesWithTheirSizesAndItsDirectories()
    {
        InDirectory(directory =>
        {
            File.WriteAllText(Path.Combine(directory, "a.bin"), "12345");
            string below = Directory.CreateDirectory(Path.Combine(directory, "sub")).FullName;
            File.WriteAllText(Path.Combine(below, "c.bin"), "1");

            BatDirectoryContents contents = Files.List(directory);

            Assert.IsNull(contents.Error);
            CollectionAssert.AreEquivalent(new[] { new BatDirectoryEntry("a.bin", 5, false), new BatDirectoryEntry("sub", null, true) }, contents.Entries.ToArray());
        });
    }

    [TestMethod]
    public void Describe_Link_GivesItsNameAlone()
    {
        Assert.AreEqual(new BatDirectoryEntry("link", null, false), DiskBatUserFiles.Describe(new DirectoryInfo("link"), isLink: true));
    }

    [TestMethod]
    public void ListCreateDirectory_FileElsewhereThanWindows_GiveTheSystemsError()
    {
        InDirectory(directory =>
        {
            DiskBatUserFiles files = new(windows: false);
            string path = Path.Combine(directory, "file");
            File.WriteAllText(path, "x");

            Assert.AreEqual("Not a directory (os error 20)", files.List(path).Error);
            Assert.AreEqual("File exists (os error 17)", files.CreateDirectory(path));
        });
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void ListCreateDirectory_FileOnWindows_GiveTheErrorsBatPrinted()
    {
        InDirectory(directory =>
        {
            string path = Path.Combine(directory, "file");
            File.WriteAllText(path, "x");

            Assert.AreEqual("The directory name is invalid. (os error 267)", Files.List(path).Error);
            Assert.AreEqual("Cannot create a file when that file already exists. (os error 183)", Files.CreateDirectory(path));
        });
    }

    [TestMethod]
    public void CreateDirectory_NoneThereEmptyOne_CreatesThoseAboveItToo()
    {
        InDirectory(directory =>
        {
            string path = Path.Combine(directory, "a", "b");

            Assert.IsNull(Files.CreateDirectory(path));
            Assert.IsNull(Files.CreateDirectory(path));
            Assert.IsNull(Files.CreateDirectory(string.Empty));

            Assert.IsTrue(Directory.Exists(path));
        });
    }

    [TestMethod]
    [DataRow(true, false)]
    [DataRow(true, true)]
    [DataRow(false, false)]
    public void DeleteFile_File_DeletesItEvenWhenReadOnlyOnWindows(bool windows, bool readOnly)
    {
        InDirectory(directory =>
        {
            string path = Path.Combine(directory, "themes.bin");
            File.WriteAllText(path, "x");
            File.SetAttributes(path, readOnly ? FileAttributes.ReadOnly : FileAttributes.Normal);

            // Only Windows lets the attribute stand in the way.
            Assert.IsNull(new DiskBatUserFiles(windows).DeleteFile(path));

            Assert.IsFalse(File.Exists(path));
        });
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void DeleteFile_LinkToAReadOnlyFile_DeletesTheLinkAndLeavesTheFileAsItWas()
    {
        InDirectory(directory =>
        {
            string target = Path.Combine(directory, "outside.txt");
            string link = Path.Combine(directory, "themes.bin");
            File.WriteAllText(target, "x");
            File.SetAttributes(target, FileAttributes.ReadOnly);
            _ = File.CreateSymbolicLink(link, target);

            Assert.IsNull(Files.DeleteFile(link));

            Assert.IsFalse(Path.Exists(link));
            Assert.IsTrue(File.GetAttributes(target).HasFlag(FileAttributes.ReadOnly));
        });
    }

    [TestMethod]
    public void EveryChange_WhereSideEffectsAreRefused_ChangesNothing()
    {
        InDirectory(directory =>
        {
            string path = Path.Combine(directory, "themes.bin");
            File.WriteAllText(path, "x");
            string[] errors;
            using (SideEffectGate.StartRefusing())
            {
                errors = [Files.DeleteFile(path)!, Files.Write(path, "y")!, Files.CreateDirectory(Path.Combine(directory, "new"))!];
            }

            Assert.IsTrue(errors.All(error => error.EndsWith(" is not allowed here", StringComparison.Ordinal)), string.Join('\n', errors));
            Assert.AreEqual("x", File.ReadAllText(path));
            Assert.HasCount(1, Directory.GetFileSystemEntries(directory));
        });
    }

    private static void InDirectory(Action<string> test)
    {
        string directory = Directory.CreateTempSubdirectory("snip-view-").FullName;
        try
        {
            test(directory);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
