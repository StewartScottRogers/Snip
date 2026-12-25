using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using Snip.Miller.Records;
using Snip.SideEffects;

namespace Snip.Miller;

[TestClass]
public sealed class MillerDiskFilesTests
{
    private string directory = string.Empty;

    [TestInitialize]
    public void CreateDirectory()
    {
        this.directory = Directory.CreateTempSubdirectory("snip-miller-").FullName;
    }

    [TestCleanup]
    public void DeleteDirectory() => Directory.Delete(this.directory, recursive: true);

    [TestMethod]
    public void ReadText_ExistingFile_GivesItsText()
    {
        string path = this.Write("a.txt", "--ojson\n");

        Assert.AreEqual("--ojson\n", new MillerDiskFiles(true).ReadText(path).Contents);
    }

    [TestMethod]
    public void NamesInFolder_Folder_GivesFilesAndFoldersAlsoHiddenOnes()
    {
        string hidden = this.Write("hidden.csv", string.Empty);
        this.Write(".dot", string.Empty);
        Directory.CreateDirectory(Path.Combine(this.directory, "sub", "deeper"));
        if (OperatingSystem.IsWindows())
        {
            File.SetAttributes(hidden, FileAttributes.Hidden | FileAttributes.System);
        }

        IReadOnlyList<string>? names = new MillerDiskFiles(OperatingSystem.IsWindows()).NamesInFolder(this.directory);

        Assert.AreEqual(".dot|hidden.csv|sub", string.Join('|', names!.Order(StringComparer.Ordinal)));
    }

    [TestMethod]
    public void NamesInFolder_NoFolder_GivesNull()
    {
        MillerDiskFiles files = new(OperatingSystem.IsWindows());

        Assert.IsNull(files.NamesInFolder(Path.Combine(this.directory, "missing")));
        Assert.IsNull(files.NamesInFolder(this.Write("a.csv", string.Empty)));
    }

    [TestMethod]
    public void ReadText_MissingFile_GivesGosOpenError()
    {
        string path = Path.Combine(this.directory, "missing");

        Assert.AreEqual($"open {path}: The system cannot find the file specified.", new MillerDiskFiles(true).ReadText(path).ErrorText);
        Assert.AreEqual($"open {path}: no such file or directory", new MillerDiskFiles(false).ReadText(path).ErrorText);
    }

    /// <summary>Go reads bytes: no mark picks another encoding, and the UTF-8 one is the first character (measured with <c>template -t</c>, <c>-s</c>, <c>--files</c> and <c>MLRRC</c>).</summary>
    [TestMethod]
    [DataRow(new byte[] { 0xEF, 0xBB, 0xBF, (byte)'a' }, "\uFEFFa")]
    [DataRow(new byte[] { 0xEF, 0xBB, 0xBF, 0xEF, 0xBB, 0xBF }, "\uFEFF\uFEFF")]
    [DataRow(new byte[] { 0xFF, 0xFE, (byte)'a', 0 }, "\u00ff\u00fea\0")]
    [DataRow(new byte[] { 0xFE, 0xFF, 0, (byte)'a' }, "\u00fe\u00ff\0a")]
    [DataRow(new byte[0], "")]
    public void ReadTextAndReadPrograms_ByteOrderMark_IsKeptAsData(byte[] bytes, string expectedWithBytesAsLatin1)
    {
        string expected = string.Concat(expectedWithBytesAsLatin1.Select(unit => unit is >= '\u0080' and <= '\u00ff' ? MillerTextEncoding.HoldByte((byte)unit) : unit));
        string path = Path.Combine(this.directory, "x.mlr");
        File.WriteAllBytes(path, bytes);
        MillerDiskFiles files = new(OperatingSystem.IsWindows());

        Assert.AreEqual(expected, files.ReadText(path).Contents);
        Assert.AreEqual(expected, files.ReadPrograms(path).Single());
        Assert.AreEqual(expected, files.ReadPrograms(this.directory).Single());
    }

    [TestMethod]
    public void ReadText_FileAnotherProgramWrites_IsShared()
    {
        string path = Path.Combine(this.directory, "x.csv");
        using FileStream writer = new(path, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);
        writer.Write("a,b\n"u8);
        writer.Flush();

        Assert.AreEqual("a,b\n", new MillerDiskFiles(OperatingSystem.IsWindows()).ReadText(path).Contents);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [SupportedOSPlatform("windows")]
    public void ReadTextAndReadPrograms_FileHeldByAnother_GiveGosErrorWithoutTheFullPath()
    {
        string path = this.Write("x.csv", "a,b\n");
        MillerDiskFiles files = new(true);
        string opened;
        string read;
        string program;
        using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            opened = files.ReadText(path).ErrorText!;
            program = Assert.ThrowsExactly<IOException>(() => files.ReadPrograms(path)).Message;
        }

        using (FileStream locked = new(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
        {
            locked.Lock(0, 1);
            read = files.ReadText(path).ErrorText!;
            using Stream verbFile = files.OpenVerbFile(path);
            Assert.AreEqual(read, Assert.ThrowsExactly<IOException>(() => verbFile.ReadByte()).Message);
        }

        Assert.AreEqual($"open {path}: The process cannot access the file because it is being used by another process.", opened);
        Assert.AreEqual(opened, program);
        Assert.AreEqual($"read {path}: The process cannot access the file because another process has locked a portion of the file.", read);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [SupportedOSPlatform("windows")]
    public void ReadTextAndReadPrograms_FolderThatMayNotBeListed_GiveGosOpenError()
    {
        DirectoryInfo folder = Directory.CreateDirectory(Path.Combine(this.directory, "shut"));
        FileSystemAccessRule noListing = new(WindowsIdentity.GetCurrent().User!, FileSystemRights.ListDirectory, AccessControlType.Deny);
        DirectorySecurity security = folder.GetAccessControl();
        security.AddAccessRule(noListing);
        folder.SetAccessControl(security);
        MillerDiskFiles files = new(true);

        string? text = files.ReadText(folder.FullName).ErrorText;
        string program = Assert.ThrowsExactly<IOException>(() => files.ReadPrograms(folder.FullName)).Message;
        security.RemoveAccessRule(noListing);
        folder.SetAccessControl(security);

        Assert.AreEqual($"open {folder.FullName}: Access is denied.", text);
        Assert.AreEqual(text, program);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [UnsupportedOSPlatform("windows")]
    public void ReadTextAndReadPrograms_NoReadPermission_GiveGosOpenError()
    {
        if (Environment.IsPrivilegedProcess)
        {
            Assert.Inconclusive("The administrator may read every file.");
        }

        string file = this.Write("x.csv", "a,b\n");
        File.SetUnixFileMode(file, UnixFileMode.None);
        DirectoryInfo folder = Directory.CreateDirectory(Path.Combine(this.directory, "shut"), UnixFileMode.UserExecute);
        MillerDiskFiles files = new(false);

        string? folderText = files.ReadText(folder.FullName).ErrorText;
        string folderProgram = Assert.ThrowsExactly<IOException>(() => files.ReadPrograms(folder.FullName)).Message;
        File.SetUnixFileMode(folder.FullName, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

        Assert.AreEqual($"open {file}: permission denied", files.ReadText(file).ErrorText);
        Assert.AreEqual($"open {file}: permission denied", Assert.ThrowsExactly<IOException>(() => files.ReadPrograms(file)).Message);
        Assert.AreEqual(($"open {folder.FullName}: permission denied", $"open {folder.FullName}: permission denied"), (folderText, folderProgram));
    }

    /// <summary>Windows calls the path missing, as Go does there; elsewhere what is wrong is the file in the middle of the path.</summary>
    [TestMethod]
    public void ReadTextAndReadPrograms_PathThroughAFile_GivesNotADirectoryOutsideWindows()
    {
        string path = Path.Combine(this.Write("x.csv", "a,b\n"), "sub", "y.csv");

        Assert.AreEqual($"open {path}: not a directory", new MillerDiskFiles(false).ReadText(path).ErrorText);
        Assert.AreEqual($"stat {path}: not a directory", Assert.ThrowsExactly<IOException>(() => new MillerDiskFiles(false).ReadPrograms(path)).Message);
        Assert.AreEqual($"open {path}: The system cannot find the path specified.", new MillerDiskFiles(true).ReadText(path).ErrorText);
        Assert.AreEqual("open nosuch.csv: no such file or directory", new MillerDiskFiles(false).ReadText("nosuch.csv").ErrorText);
        Assert.AreEqual("open nosuch/x.csv: no such file or directory", new MillerDiskFiles(false).ReadText("nosuch/x.csv").ErrorText);
        Assert.AreEqual("open : no such file or directory", new MillerDiskFiles(false).ReadText(string.Empty).ErrorText);
    }

    [TestMethod]
    public void OpenInput_ExistingFile_ReadsItsText()
    {
        string path = this.Write("in.csv", "\uFEFFa,b\n");

        using StreamReader reader = new(new MillerDiskFiles(true).OpenInput(path), new System.Text.UTF8Encoding(false), detectEncodingFromByteOrderMarks: false);

        Assert.AreEqual("\uFEFFa,b\n", reader.ReadToEnd());
    }

    [TestMethod]
    public void OpenInput_MissingFileOrDirectory_ThrowsGosOpenError()
    {
        string path = Path.Combine(this.directory, "nodir", "x.csv");

        IOException windows = Assert.ThrowsExactly<IOException>(() => new MillerDiskFiles(true).OpenInput(path));
        IOException elsewhere = Assert.ThrowsExactly<IOException>(() => new MillerDiskFiles(false).OpenInput(path));

        Assert.AreEqual($"open {path}: The system cannot find the path specified.", windows.Message);
        Assert.AreEqual($"open {path}: no such file or directory", elsewhere.Message);
    }

    [TestMethod]
    public void OpenInput_Directory_ThrowsAReadError()
    {
        Assert.AreEqual($"read {this.directory}: Incorrect function.", Assert.ThrowsExactly<IOException>(() => new MillerDiskFiles(true).OpenInput(this.directory)).Message);
        Assert.AreEqual($"read {this.directory}: is a directory", Assert.ThrowsExactly<IOException>(() => new MillerDiskFiles(false).OpenInput(this.directory)).Message);
    }

    [TestMethod]
    public void ReadPrograms_FileOrDirectory_GivesEachMlrFileInNameOrder()
    {
        string file = this.Write("b.mlr", "$b=2");
        this.Write("a.mlr", "$a=1");
        this.Write("c.txt", "ignored");
        MillerDiskFiles files = new(true);

        Assert.AreEqual("$b=2", files.ReadPrograms(file).Single());
        CollectionAssert.AreEqual(new[] { "$a=1", "$b=2" }, files.ReadPrograms(this.directory).ToArray());
    }

    [TestMethod]
    public void ReadPrograms_MissingPath_ThrowsGosStatError()
    {
        string path = Path.Combine(this.directory, "nosuch.mlr");

        Assert.AreEqual($"GetFileAttributesEx {path}: The system cannot find the file specified.", Assert.ThrowsExactly<IOException>(() => new MillerDiskFiles(true).ReadPrograms(path)).Message);
        Assert.AreEqual($"stat {path}: no such file or directory", Assert.ThrowsExactly<IOException>(() => new MillerDiskFiles(false).ReadPrograms(path)).Message);
        Assert.AreEqual("stat : no such file or directory", Assert.ThrowsExactly<IOException>(() => new MillerDiskFiles(false).ReadPrograms(string.Empty)).Message);
    }

    [TestMethod]
    public void Open_TruncatesOrAppends()
    {
        string path = Path.Combine(this.directory, "out.txt");
        MillerDiskFiles files = new(true);

        using (TextWriter writer = files.Open(path, append: false))
        {
            writer.Write("one\n");
        }

        using (TextWriter writer = files.Open(path, append: true))
        {
            writer.Write("two\n");
        }

        Assert.AreEqual("one\ntwo\n", File.ReadAllText(path));
    }

    [TestMethod]
    public void Open_MissingDirectory_ThrowsGosOpenError()
    {
        string path = Path.Combine(this.directory, "nodir", "out.txt");

        Assert.AreEqual($"open {path}: The system cannot find the path specified.", Assert.ThrowsExactly<IOException>(() => new MillerDiskFiles(true).Open(path, append: false)).Message);
    }

    [TestMethod]
    public void Open_Directory_ThrowsGosOpenErrorOnEveryPlatform()
    {
        foreach (bool windows in new[] { true, false })
        {
            Assert.AreEqual($"open {this.directory}: is a directory", Assert.ThrowsExactly<IOException>(() => new MillerDiskFiles(windows).Open(this.directory, append: false)).Message);
        }
    }

    /// <summary><c>mlr tee in.csv in.csv</c> empties the file and then reads it, so neither opening may lock the other out.</summary>
    [TestMethod]
    public void Open_FileAlsoBeingRead_IsShared()
    {
        string path = this.Write("both.txt", "old");
        MillerDiskFiles files = new(true);

        using TextWriter writer = files.Open(path, append: false);
        using StreamReader reader = new(files.OpenInput(path));
        using TextWriter second = files.Open(path, append: true);

        Assert.AreEqual(string.Empty, reader.ReadToEnd());
    }

    [TestMethod]
    public void CreateDirectory_MissingFolders_AreMadeOneByOneAsThePathIsWritten()
    {
        MillerDiskFiles files = new(true);

        files.CreateDirectory(this.directory + "/x//y/../z/");
        files.CreateDirectory(Path.Combine(this.directory, "x", "z"));

        CollectionAssert.AreEquivalent(
            new[] { Path.Combine("x", "y"), Path.Combine("x", "z"), "x" },
            Directory.GetFileSystemEntries(this.directory, "*", SearchOption.AllDirectories).Select(path => Path.GetRelativePath(this.directory, path)).ToArray());
    }

    [TestMethod]
    public void CreateDirectory_FileInTheWay_ThrowsGosMkdirErrorNamingTheFile()
    {
        string file = this.Write("f", "x");

        Assert.AreEqual($"mkdir {file}: The system cannot find the path specified.", Assert.ThrowsExactly<IOException>(() => new MillerDiskFiles(true).CreateDirectory(Path.Combine(file, "new"))).Message);
        Assert.AreEqual($"mkdir {file}: not a directory", Assert.ThrowsExactly<IOException>(() => new MillerDiskFiles(false).CreateDirectory(file)).Message);
    }

    [TestMethod]
    public void CreateDirectory_NameNoFolderCanHave_ThrowsGosMkdirError()
    {
        string path = Path.Combine(this.directory, "a\0b");

        StringAssert.StartsWith(Assert.ThrowsExactly<IOException>(() => new MillerDiskFiles(true).CreateDirectory(path)).Message, $"mkdir {path}: ");
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Open_NameWindowsForbids_GivesWindowsReasonWithoutTheFullPath()
    {
        string path = Path.Combine(this.directory, "a?b");

        Assert.AreEqual($"open {path}: The filename, directory name, or volume label syntax is incorrect.", Assert.ThrowsExactly<IOException>(() => new MillerDiskFiles(true).Open(path, append: false)).Message);
        Assert.AreEqual($"mkdir {path}: The filename, directory name, or volume label syntax is incorrect.", Assert.ThrowsExactly<IOException>(() => new MillerDiskFiles(true).CreateDirectory(path)).Message);
    }

    [TestMethod]
    public void CreateDirectoryAndOpen_WhileRefusing_LeaveNothingBehind()
    {
        MillerDiskFiles files = new(true);
        using SideEffectRefusalScope refusing = SideEffectGate.StartRefusing();

        Assert.ThrowsExactly<SideEffectRefusedException>(() => files.CreateDirectory(Path.Combine(this.directory, "new", "er")));
        Assert.ThrowsExactly<SideEffectRefusedException>(() => files.Open(Path.Combine(this.directory, "new.txt"), append: false));
        files.CreateDirectory(this.directory);

        Assert.IsEmpty(Directory.GetFileSystemEntries(this.directory));
    }

    [TestMethod]
    public void CreateReplacement_Replaced_TakesTheOriginalsPlace()
    {
        string path = this.Write("in.csv", "old");

        using (IMillerReplacementFile replacement = new MillerDiskFiles(true).CreateReplacement(path))
        {
            replacement.Content.Write("new"u8);
            Assert.AreEqual("old", File.ReadAllText(path));
            replacement.ReplaceOriginal();
        }

        Assert.AreEqual("new", File.ReadAllText(path));
        CollectionAssert.AreEqual(new[] { path }, Directory.GetFileSystemEntries(this.directory));
    }

    [TestMethod]
    public void CreateReplacement_DisposedUnused_LeavesOnlyTheOriginal()
    {
        string path = this.Write("in.csv", "old");

        using (IMillerReplacementFile replacement = new MillerDiskFiles(true).CreateReplacement(path))
        {
            replacement.Content.Write("half"u8);
        }

        Assert.AreEqual("old", File.ReadAllText(path));
        CollectionAssert.AreEqual(new[] { path }, Directory.GetFileSystemEntries(this.directory));
    }

    [TestMethod]
    public void CreateReplacement_NamesAlreadyTaken_LeavesWhatHasThemAlone()
    {
        string path = this.Write("in.csv", "old");
        string file = this.Write("mlr-in-place-1", "someone's file");
        string folder = Directory.CreateDirectory(Path.Combine(this.directory, "mlr-in-place-2")).FullName;
        int number = 0;

        using (IMillerReplacementFile replacement = new MillerDiskFiles(true, () => ++number).CreateReplacement(path))
        {
            replacement.Content.Write("new"u8);
            Assert.IsTrue(File.Exists(Path.Combine(this.directory, "mlr-in-place-3")));
        }

        Assert.AreEqual("someone's file", File.ReadAllText(file));
        CollectionAssert.AreEquivalent(new[] { path, file, folder }, Directory.GetFileSystemEntries(this.directory));
    }

    [TestMethod]
    public void CreateReplacement_EveryNameTaken_ThrowsAndLeavesThatFileAlone()
    {
        string path = this.Write("in.csv", "old");
        string taken = this.Write("mlr-in-place-7", "someone's file");

        IOException exception = Assert.ThrowsExactly<IOException>(() => new MillerDiskFiles(true, () => 7).CreateReplacement(path));

        StringAssert.StartsWith(exception.Message, $"open {taken}: ");
        Assert.AreEqual("someone's file", File.ReadAllText(taken));
    }

    /// <summary>Links need a privilege on Windows, so what a link of the temporary name leads to is pinned elsewhere only.</summary>
    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void CreateReplacement_LinksOfThatName_AreNotFollowed()
    {
        string path = this.Write("in.csv", "old");
        string target = this.Write("target", "someone's file");
        string missing = Path.Combine(this.directory, "missing");
        File.CreateSymbolicLink(Path.Combine(this.directory, "mlr-in-place-1"), target);
        File.CreateSymbolicLink(Path.Combine(this.directory, "mlr-in-place-2"), missing);
        int number = 0;

        using (IMillerReplacementFile replacement = new MillerDiskFiles(false, () => ++number).CreateReplacement(path))
        {
            replacement.Content.Write("new"u8);
        }

        Assert.AreEqual("someone's file", File.ReadAllText(target));
        Assert.IsFalse(File.Exists(missing));
        Assert.HasCount(4, Directory.GetFileSystemEntries(this.directory));
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [UnsupportedOSPlatform("windows")]
    [DataRow(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.OtherWrite)]
    [DataRow(UnixFileMode.UserRead, DisplayName = "read-only")]
    public void CreateReplacement_OffWindows_KeepsTheOriginalsMode(UnixFileMode mode)
    {
        string path = this.Write("in.csv", "old");
        File.SetUnixFileMode(path, mode);

        using (IMillerReplacementFile replacement = new MillerDiskFiles(false, () => 1).CreateReplacement(path))
        {
            Assert.AreEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(Path.Combine(this.directory, "mlr-in-place-1")));
            replacement.Content.Write("new"u8);
            replacement.ReplaceOriginal();
        }

        Assert.AreEqual("new", File.ReadAllText(path));
        Assert.AreEqual(mode, File.GetUnixFileMode(path));
    }

    /// <summary>As mlr does: the link becomes a file, and what it led to is not changed.</summary>
    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [UnsupportedOSPlatform("windows")]
    public void CreateReplacement_OriginalIsALink_ReplacesTheLinkWithTheTargetsMode()
    {
        string target = this.Write("target.csv", "old");
        const UnixFileMode Mode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead;
        File.SetUnixFileMode(target, Mode);
        string link = Path.Combine(this.directory, "link.csv");
        File.CreateSymbolicLink(link, target);

        using (IMillerReplacementFile replacement = new MillerDiskFiles(false).CreateReplacement(link))
        {
            replacement.Content.Write("new"u8);
            replacement.ReplaceOriginal();
        }

        Assert.AreEqual(("old", "new"), (File.ReadAllText(target), File.ReadAllText(link)));
        Assert.IsNull(new FileInfo(link).LinkTarget);
        Assert.AreEqual(Mode, File.GetUnixFileMode(link));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void ReplaceOriginal_ReadOnlyFileOnWindows_ThrowsGosRenameErrorAndKeepsIt()
    {
        string path = this.Write("in.csv", "old");
        File.SetAttributes(path, FileAttributes.ReadOnly);
        IMillerReplacementFile replacement = new MillerDiskFiles(true, () => 1).CreateReplacement(path);
        replacement.Content.Write("new"u8);

        string message = Assert.ThrowsExactly<IOException>(replacement.ReplaceOriginal).Message;
        replacement.Dispose();
        File.SetAttributes(path, FileAttributes.Normal);

        Assert.AreEqual($"rename {Path.Combine(this.directory, "mlr-in-place-1")} {path}: Access is denied.", message);
        Assert.AreEqual("old", File.ReadAllText(path));
        CollectionAssert.AreEqual(new[] { path }, Directory.GetFileSystemEntries(this.directory));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Dispose_ReplacementAnotherProgramHolds_SaysThatItStays()
    {
        string path = this.Write("in.csv", "old");
        string temporary = Path.Combine(this.directory, "mlr-in-place-1");
        IMillerReplacementFile replacement = new MillerDiskFiles(true, () => 1).CreateReplacement(path);

        using (new FileStream(temporary, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            StringAssert.StartsWith(Assert.ThrowsExactly<IOException>(replacement.Dispose).Message, $"remove {temporary}: ");
        }

        Assert.AreEqual("old", File.ReadAllText(path));
    }

    /// <summary>Another name would not help then, so only one is tried.</summary>
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [SupportedOSPlatform("windows")]
    public void CreateReplacement_FolderThatTakesNoFiles_ThrowsGosOpenErrorAtOnce()
    {
        string path = this.Write("in.csv", "old");
        DirectoryInfo folder = new(this.directory);
        FileSystemAccessRule noFiles = new(WindowsIdentity.GetCurrent().User!, FileSystemRights.CreateFiles, AccessControlType.Deny);
        DirectorySecurity security = folder.GetAccessControl();
        security.AddAccessRule(noFiles);
        folder.SetAccessControl(security);
        int number = 0;

        string message = Assert.ThrowsExactly<IOException>(() => new MillerDiskFiles(true, () => ++number).CreateReplacement(path)).Message;
        security.RemoveAccessRule(noFiles);
        folder.SetAccessControl(security);

        Assert.AreEqual(($"open {Path.Combine(this.directory, "mlr-in-place-1")}: Access is denied.", 1), (message, number));
        Assert.AreEqual("old", File.ReadAllText(path));
    }

    [TestMethod]
    public void TemporaryPath_WithOrWithoutAFolder_IsInTheFilesOwn()
    {
        Assert.AreEqual(Path.Combine(".", "mlr-in-place-5"), MillerDiskFiles.TemporaryPath("x.csv", 5));
        Assert.AreEqual(Path.Combine("sub", "mlr-in-place-5"), MillerDiskFiles.TemporaryPath("sub/x.csv", 5));
    }

    [TestMethod]
    public void CreateReplacement_MissingFileOrFolder_ThrowsGosStatOrReadError()
    {
        string missing = Path.Combine(this.directory, "nosuch.csv");

        Assert.AreEqual($"GetFileAttributesEx {missing}: The system cannot find the file specified.", ReplacementError(true, missing));
        Assert.AreEqual($"stat {missing}: no such file or directory", ReplacementError(false, missing));
        Assert.AreEqual($"read {this.directory}: Incorrect function.", ReplacementError(true, this.directory));
        Assert.IsEmpty(Directory.GetFileSystemEntries(this.directory));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void CreateReplacement_DeviceOrNameWindowsForbids_IsRefused()
    {
        string forbidden = Path.Combine(this.directory, "a?b");

        Assert.AreEqual("NUL is a pipe or a device, and is not updateable in place", ReplacementError(true, "NUL"));
        Assert.AreEqual($"CreateFile {forbidden}: The filename, directory name, or volume label syntax is incorrect.", ReplacementError(true, forbidden));
    }

    [TestMethod]
    public void ThrowIfNotFound_MissingFile_ThrowsGosStatError()
    {
        string missing = Path.Combine(this.directory, "nosuch.csv");

        Assert.AreEqual($"GetFileAttributesEx {missing}: The system cannot find the file specified.", NotFoundError(true, missing));
        Assert.AreEqual($"stat {missing}: no such file or directory", NotFoundError(false, missing));
    }

    /// <summary>Go's <c>os.IsNotExist</c> is false for <c>ENOTDIR</c>, and true for the error Windows gives.</summary>
    [TestMethod]
    public void ThrowIfNotFound_PathThroughAFile_ThrowsOnWindowsOnly()
    {
        string path = Path.Combine(this.Write("in.csv", "old"), "x.csv");

        new MillerDiskFiles(false).ThrowIfNotFound(path);

        Assert.AreEqual($"GetFileAttributesEx {path}: The system cannot find the path specified.", NotFoundError(true, path));
        Assert.AreEqual($"stat {path}: not a directory", ReplacementError(false, path));
    }

    [TestMethod]
    public void ThrowIfNotFound_FileOrFolder_ThrowsNothing()
    {
        MillerDiskFiles files = new(OperatingSystem.IsWindows());

        files.ThrowIfNotFound(this.Write("in.csv", "old"));
        files.ThrowIfNotFound(this.directory);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void ThrowIfNotFound_NameWindowsForbids_ThrowsNothing() => new MillerDiskFiles(true).ThrowIfNotFound("file://x.csv");

    [TestMethod]
    public void CreateReplacement_WhileRefusing_MakesNoFile()
    {
        string path = this.Write("in.csv", "old");
        using SideEffectRefusalScope refusing = SideEffectGate.StartRefusing();

        Assert.ThrowsExactly<SideEffectRefusedException>(() => new MillerDiskFiles(true).CreateReplacement(path));

        Assert.AreEqual("old", File.ReadAllText(path));
        CollectionAssert.AreEqual(new[] { path }, Directory.GetFileSystemEntries(this.directory));
    }

    [TestMethod]
    public void ReadStatus_FileDirectoryOrMissing_GivesItsStatus()
    {
        string path = this.Write("s.txt", "12345");
        MillerDiskFiles files = new(true);

        Dsl.Functions.MillerFileStatus? file = files.ReadStatus(path);
        Dsl.Functions.MillerFileStatus? folder = files.ReadStatus(this.directory);

        Assert.AreEqual(("s.txt", 5L, false), (file!.Name, file.Size, file.IsDirectory));
        Assert.IsTrue(folder!.IsDirectory);
        Assert.IsNull(files.ReadStatus(Path.Combine(this.directory, "missing")));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void ReadStatus_ReadOnlyFile_HasNoWriteBits()
    {
        string path = this.Write("r.txt", "x");
        File.SetAttributes(path, FileAttributes.ReadOnly);

        int mode = new MillerDiskFiles(true).ReadStatus(path)!.Mode;
        File.SetAttributes(path, FileAttributes.Normal);

        Assert.AreEqual(0b100_100_100, mode);
    }

    [TestMethod]
    [DataRow(typeof(FileNotFoundException), "The system cannot find the file specified.", "no such file or directory")]
    [DataRow(typeof(ArgumentException), "The system cannot find the file specified.", "no such file or directory")]
    [DataRow(typeof(DirectoryNotFoundException), "The system cannot find the path specified.", "no such file or directory")]
    [DataRow(typeof(UnauthorizedAccessException), "Access is denied.", "permission denied")]
    [DataRow(typeof(PathTooLongException), "The filename or extension is too long.", "file name too long")]
    [DataRow(typeof(EndOfStreamException), "end", "end")]
    public void Reason_Failure_GivesTheOperatingSystemsWording(Type exceptionType, string windows, string elsewhere)
    {
        Exception exception = exceptionType == typeof(EndOfStreamException) ? new EndOfStreamException("end") : (Exception)Activator.CreateInstance(exceptionType)!;

        Assert.AreEqual((windows, elsewhere), (new MillerDiskFiles(true).Reason(exception), new MillerDiskFiles(false).Reason(exception)));
    }

    /// <summary>The texts are .NET's own for a loop of links on Linux, and for a name that ends in a separator on Windows.</summary>
    [TestMethod]
    public void Reason_OtherFailure_IsTheOperatingSystemsTextWithoutThePathDotNetAdds()
    {
        Assert.AreEqual("too many levels of symbolic links", new MillerDiskFiles(false).Reason(new IOException("Too many levels of symbolic links : '/x/ : 'y'")));
        Assert.AreEqual("The directory name is invalid.", new MillerDiskFiles(true).Reason(new IOException(@"The directory name is invalid. : 'C:\x\in.csv\'.")));
        Assert.AreEqual(string.Empty, new MillerDiskFiles(false).Reason(new IOException(string.Empty)));
    }

    [TestMethod]
    [DataRow(28)]
    [DataRow(unchecked((int)0x80070070))]
    public void Reason_DiskIsFull_LeavesOutThePathDotNetAdds(int result)
    {
        IOException exception = new("No space left on device : '/x'", result);

        Assert.AreEqual(
            ("There is not enough space on the disk.", "no space left on device"),
            (new MillerDiskFiles(true).Reason(exception), new MillerDiskFiles(false).Reason(exception)));
    }

    [TestMethod]
    public void ReadText_DirectoryOrEmptyPath_GivesGosReadOrOpenError()
    {
        MillerDiskFiles windows = new(true);

        Assert.AreEqual($"read {this.directory}: Incorrect function.", windows.ReadText(this.directory).ErrorText);
        Assert.AreEqual($"read {this.directory}: is a directory", new MillerDiskFiles(false).ReadText(this.directory).ErrorText);
        Assert.AreEqual("open : The system cannot find the file specified.", windows.ReadText(string.Empty).ErrorText);
        Assert.AreEqual("open : The system cannot find the file specified.", Assert.ThrowsExactly<IOException>(() => windows.OpenInput(string.Empty)).Message);
    }

    private static string NotFoundError(bool windows, string path) =>
        Assert.ThrowsExactly<IOException>(() => new MillerDiskFiles(windows).ThrowIfNotFound(path)).Message;

    private static string ReplacementError(bool windows, string path) =>
        Assert.ThrowsExactly<IOException>(() => new MillerDiskFiles(windows).CreateReplacement(path)).Message;

    private string Write(string name, string text)
    {
        string path = Path.Combine(this.directory, name);
        File.WriteAllText(path, text);
        return path;
    }
}
