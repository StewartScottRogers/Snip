using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Arguments.UnitTests.Input;

/// <summary>
/// Opening a file as CPython does. The Windows answers were measured with the C runtime's <c>_wopen</c> on Windows 11, the
/// others with <c>open</c> on Linux (ADR-0308).
/// </summary>
[TestClass]
public sealed class PythonFileOpeningTests
{
    private const int LargerThanAnyBuffer = 1 << 20;

    private string directory = string.Empty;

    private string FilePath => Path.Join(directory, "in.csv");

    [TestInitialize]
    public void CreateDirectory() => directory = Directory.CreateTempSubdirectory("snip-csvkit-opening-").FullName;

    [TestCleanup]
    public void DeleteDirectory() => Directory.Delete(directory, recursive: true);

    [TestMethod]
    [DataRow(FileAccess.Write, FileShare.Read)]
    [DataRow(FileAccess.ReadWrite, FileShare.Read)]
    [DataRow(FileAccess.Write, FileShare.ReadWrite)]
    [DataRow(FileAccess.Read, FileShare.Read)]
    public void OpenForReading_FileHeldWithReadingShared_ReadsIt(FileAccess access, FileShare share)
    {
        File.WriteAllText(FilePath, "a\n1\n");
        using FileStream holder = new(FilePath, FileMode.Open, access, share);

        Assert.AreEqual("a\n1\n", ReadAll());
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow(FileShare.None, FileOptions.None)]
    [DataRow(FileShare.Write, FileOptions.None)]
    [DataRow(FileShare.ReadWrite | FileShare.Delete, FileOptions.DeleteOnClose)]
    public void OpenForReading_HolderThatRefusesTheCRuntimeOnWindows_IsPermissionError(FileShare share, FileOptions options)
    {
        File.WriteAllText(FilePath, "a\n1\n");
        using FileStream holder = new(FilePath, FileMode.Open, FileAccess.Write, share, 4096, options);
        CsvkitInputFile file = CsvkitInputFile.Open(FilePath, "utf-8", TextReader.Null, PythonFileOpening.OpenForReading);

        PythonException error = Assert.ThrowsExactly<PythonException>(() => file.Lines.ToArray());

        Assert.AreEqual("PermissionError", error.TypeName);
        Assert.AreEqual($"[Errno 13] Permission denied: {PythonStrings.Repr(FilePath)}", error.Message);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void OpenForReading_FileLockedByItsWriterOffWindows_ReadsIt()
    {
        File.WriteAllText(FilePath, "a\n1\n");
        using FileStream holder = new(FilePath, FileMode.Open, FileAccess.Write, FileShare.None);

        Assert.AreEqual("a\n1\n", ReadAll());
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void OpenForReading_OpenFileOffWindows_TakesNoLock()
    {
        File.WriteAllText(FilePath, "a\n1\n");
        using Stream reader = PythonFileOpening.OpenForReading(FilePath);

        using FileStream writer = new(FilePath, FileMode.Open, FileAccess.Write, FileShare.None);

        Assert.IsTrue(writer.CanWrite);
    }

    [TestMethod]
    public void OpenForReading_FileThatGrowsWhileRead_ReadsWhatWasAppended()
    {
        File.WriteAllText(FilePath, "a\n");
        using Stream reader = PythonFileOpening.OpenForReading(FilePath);
        byte[] first = new byte[2];
        reader.ReadExactly(first);

        using (FileStream writer = new(FilePath, FileMode.Append, FileAccess.Write, FileShare.Read))
        {
            writer.Write("1\n"u8);
        }

        using StreamReader rest = new(reader);
        Assert.AreEqual("1\n", rest.ReadToEnd());
    }

    [TestMethod]
    public void OpenForReading_FileThatShrinksWhileRead_EndsEarly()
    {
        File.WriteAllBytes(FilePath, new byte[LargerThanAnyBuffer]);
        using Stream reader = PythonFileOpening.OpenForReading(FilePath);
        reader.ReadExactly(new byte[1]);

        using (FileStream writer = new(FilePath, FileMode.Open, FileAccess.Write, FileShare.Read))
        {
            writer.SetLength(1);
        }

        using MemoryStream rest = new();
        reader.CopyTo(rest);
        Assert.IsLessThan(LargerThanAnyBuffer - 1, rest.Length);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void OpenForReading_OpenFileOnWindows_CannotBeDeleted()
    {
        File.WriteAllText(FilePath, "a\n1\n");
        using Stream reader = PythonFileOpening.OpenForReading(FilePath);

        Assert.ThrowsExactly<IOException>(() => File.Delete(FilePath));
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void OpenForReading_FileDeletedWhileReadOffWindows_IsStillReadToItsEnd()
    {
        File.WriteAllBytes(FilePath, new byte[LargerThanAnyBuffer]);
        using Stream reader = PythonFileOpening.OpenForReading(FilePath);
        reader.ReadExactly(new byte[1]);

        File.Delete(FilePath);

        using MemoryStream rest = new();
        reader.CopyTo(rest);
        Assert.AreEqual(LargerThanAnyBuffer - 1, rest.Length);
    }

    [TestMethod]
    public void OpenForReading_MissingFile_IsNotCreated()
    {
        Assert.ThrowsExactly<FileNotFoundException>(() => PythonFileOpening.OpenForReading(FilePath));

        Assert.IsEmpty(Directory.GetFileSystemEntries(directory));
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void OpenForReading_PathThroughAMissingDirectoryOffWindows_IsMissing()
    {
        File.WriteAllText(FilePath, "a\n1\n");

        Assert.ThrowsExactly<FileNotFoundException>(() => PythonFileOpening.OpenForReading(directory + "/missing/../in.csv"));
    }

    [TestMethod]
    public void OpenForReading_ReadOnlyFile_IsReadAndLeftUnchanged()
    {
        File.WriteAllText(FilePath, "a\n1\n");
        DateTime written = new(2020, 1, 2, 3, 4, 6, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(FilePath, written);
        File.SetAttributes(FilePath, FileAttributes.ReadOnly);
        try
        {
            using (Stream reader = PythonFileOpening.OpenForReading(FilePath))
            {
                Assert.IsFalse(reader.CanWrite);
            }

            Assert.AreEqual("a\n1\n", ReadAll());
            Assert.AreEqual(written, File.GetLastWriteTimeUtc(FilePath));
        }
        finally
        {
            File.SetAttributes(FilePath, FileAttributes.Normal);
        }
    }

    [TestMethod]
    public void OpenForReading_Directory_IsDeniedAccess() =>
        Assert.ThrowsExactly<UnauthorizedAccessException>(() => PythonFileOpening.OpenForReading(directory));

    [TestMethod]
    public void OpenForReading_PathWithNul_OpensNoFileNamedByItsStart()
    {
        File.WriteAllText(FilePath, "a\n1\n");

        Assert.ThrowsExactly<ArgumentException>(() => PythonFileOpening.OpenForReading(FilePath + "\0x"));
    }

    private string ReadAll()
    {
        using StreamReader reader = new(PythonFileOpening.OpenForReading(FilePath));
        return reader.ReadToEnd();
    }
}
