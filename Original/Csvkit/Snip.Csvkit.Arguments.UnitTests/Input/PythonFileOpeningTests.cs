using System.Runtime.Versioning;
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

    /// <summary>Each file says where it is, so a path read another way than the system reads it shows as another text or no error.</summary>
    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow("link/../in.csv", "far", DisplayName = "A link to a directory is followed before the ..")]
    [DataRow("link//.././in.csv", "far", DisplayName = "The same with an empty name and a .")]
    [DataRow("link/../../near/in.csv", "near", DisplayName = "Two .. in a row after a link")]
    [DataRow("sub/../in.csv", "near", DisplayName = "A directory that exists")]
    [DataRow("link/../in.csv.gz", "far.gz", DisplayName = "A name that says it is compressed")]
    [DataRow("link/../sub", "far sub", DisplayName = "A file whose shortened path is a directory")]
    [DataRow("link/../onlyfar.csv", "far only", DisplayName = "A file whose shortened path is missing")]
    public void OpenForReading_PathWithParentReferencesOffWindows_OpensTheFileTheSystemFinds(string path, string expected)
    {
        string near = CreateNearAndFar();

        using StreamReader reader = new(PythonFileOpening.OpenForReading($"{near}/{path}"));

        Assert.AreEqual(expected, reader.ReadToEnd());
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void OpenForReading_ParentReferencesAboveTheRootOffWindows_StayAtTheRoot()
    {
        string near = CreateNearAndFar();

        using StreamReader reader = new(PythonFileOpening.OpenForReading($"/../../..{near}/in.csv"));

        Assert.AreEqual("near", reader.ReadToEnd());
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow("missing/../in.csv", "FileNotFoundError", "[Errno 2] No such file or directory", DisplayName = "A missing directory")]
    [DataRow("missing/../../near/in.csv", "FileNotFoundError", "[Errno 2] No such file or directory", DisplayName = "A missing directory before two ..")]
    [DataRow("dangling/../in.csv", "FileNotFoundError", "[Errno 2] No such file or directory", DisplayName = "A link to nothing")]
    [DataRow("link/../onlynear.csv", "FileNotFoundError", "[Errno 2] No such file or directory", DisplayName = "A file only the shortened path names")]
    [DataRow("in.csv/../in.csv", "NotADirectoryError", "[Errno 20] Not a directory", DisplayName = "A file")]
    [DataRow("filelink/../in.csv", "NotADirectoryError", "[Errno 20] Not a directory", DisplayName = "A link to a file")]
    [DataRow("in.csv/", "NotADirectoryError", "[Errno 20] Not a directory", DisplayName = "A file with a trailing separator")]
    [DataRow("missing/..", "FileNotFoundError", "[Errno 2] No such file or directory", DisplayName = "A trailing .. after a missing directory")]
    [DataRow("in.csv/..", "NotADirectoryError", "[Errno 20] Not a directory", DisplayName = "A trailing .. after a file")]
    [DataRow("link/..", "IsADirectoryError", "[Errno 21] Is a directory", DisplayName = "A trailing .. after a link")]
    [DataRow("..", "IsADirectoryError", "[Errno 21] Is a directory", DisplayName = "Only ..")]
    public void OpenForReading_PathWithParentReferencesThatOpensNothingOffWindows_IsPythonsError(string path, string typeName, string message)
    {
        string fullPath = $"{CreateNearAndFar()}/{path}";

        PythonException error = ReadingError(fullPath);

        Assert.AreEqual(typeName, error.TypeName);
        Assert.AreEqual($"{message}: '{fullPath}'", error.Message);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void OpenForReading_LinkToItselfBeforeAParentReferenceOffWindows_IsOSError()
    {
        string path = CreateNearAndFar() + "/loop/../in.csv";

        PythonException error = ReadingError(path);

        Assert.AreEqual("OSError", error.TypeName);
        Assert.EndsWith($"] Too many levels of symbolic links: '{path}'", error.Message);
    }

    /// <summary>A directory that may not be searched stops the system; the superuser may search every directory.</summary>
    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [UnsupportedOSPlatform("windows")]
    public void OpenForReading_LockedDirectoryBeforeAParentReferenceOffWindows_IsPermissionError()
    {
        string near = CreateNearAndFar();
        File.SetUnixFileMode(near + "/sub", UnixFileMode.None);
        try
        {
            string path = near + "/sub/../in.csv";
            if (Environment.IsPrivilegedProcess)
            {
                Assert.Inconclusive("The superuser may search every directory.");
            }

            PythonException error = ReadingError(path);

            Assert.AreEqual("PermissionError", error.TypeName);
            Assert.AreEqual($"[Errno 13] Permission denied: '{path}'", error.Message);
        }
        finally
        {
            File.SetUnixFileMode(near + "/sub", UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    /// <summary>On Windows <c>_wopen</c> takes <c>x/..</c> out of the text, whatever <c>x</c> is.</summary>
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("/missing/../in.csv")]
    [DataRow("/in.csv/../in.csv")]
    public void OpenForReading_PathWithParentReferencesOnWindows_OpensTheFile(string path)
    {
        File.WriteAllText(FilePath, "a\n1\n");

        using StreamReader reader = new(PythonFileOpening.OpenForReading(directory + path));

        Assert.AreEqual("a\n1\n", reader.ReadToEnd());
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

    private static PythonException ReadingError(string path)
    {
        CsvkitInputFile file = CsvkitInputFile.Open(path, "utf-8", TextReader.Null, PythonFileOpening.OpenForReading);
        return Assert.ThrowsExactly<PythonException>(() => file.Lines.ToArray());
    }

    /// <summary>Makes the directories <c>near</c> and <c>far</c>, with files of the same names, and <c>near/link</c>, which leads to <c>far/deep</c>; returns the path of <c>near</c>.</summary>
    private string CreateNearAndFar()
    {
        string near = directory + "/near";
        string far = directory + "/far";
        Directory.CreateDirectory(near + "/sub");
        Directory.CreateDirectory(far + "/deep");
        File.WriteAllText(near + "/in.csv", "near");
        File.WriteAllText(near + "/onlynear.csv", "near only");
        File.WriteAllText(near + "/in.csv.gz", "near.gz");
        File.WriteAllText(far + "/in.csv", "far");
        File.WriteAllText(far + "/onlyfar.csv", "far only");
        File.WriteAllText(far + "/in.csv.gz", "far.gz");
        File.WriteAllText(far + "/sub", "far sub");
        File.CreateSymbolicLink(near + "/link", "../far/deep");
        File.CreateSymbolicLink(near + "/filelink", "in.csv");
        File.CreateSymbolicLink(near + "/dangling", "nowhere");
        File.CreateSymbolicLink(near + "/loop", "loop");
        return near;
    }

    private string ReadAll()
    {
        using StreamReader reader = new(PythonFileOpening.OpenForReading(FilePath));
        return reader.ReadToEnd();
    }
}
