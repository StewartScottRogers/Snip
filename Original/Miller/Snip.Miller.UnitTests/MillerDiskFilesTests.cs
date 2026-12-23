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
    public void ReadText_MissingFile_GivesGosOpenError()
    {
        string path = Path.Combine(this.directory, "missing");

        Assert.AreEqual($"open {path}: The system cannot find the file specified.", new MillerDiskFiles(true).ReadText(path).ErrorText);
        Assert.AreEqual($"open {path}: no such file or directory", new MillerDiskFiles(false).ReadText(path).ErrorText);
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
    [DataRow(typeof(EndOfStreamException), "end", "end")]
    public void Reason_Failure_GivesTheOperatingSystemsWording(Type exceptionType, string windows, string elsewhere)
    {
        Exception exception = exceptionType == typeof(EndOfStreamException) ? new EndOfStreamException("end") : (Exception)Activator.CreateInstance(exceptionType)!;

        Assert.AreEqual((windows, elsewhere), (new MillerDiskFiles(true).Reason(exception), new MillerDiskFiles(false).Reason(exception)));
    }

    [TestMethod]
    public void ReadText_DirectoryOrEmptyPath_GivesAnOpenError()
    {
        MillerDiskFiles windows = new(true);

        StringAssert.StartsWith(windows.ReadText(this.directory).ErrorText, $"open {this.directory}: ");
        Assert.AreEqual("open : The system cannot find the file specified.", windows.ReadText(string.Empty).ErrorText);
        Assert.AreEqual("open : The system cannot find the file specified.", Assert.ThrowsExactly<IOException>(() => windows.OpenInput(string.Empty)).Message);
    }

    private string Write(string name, string text)
    {
        string path = Path.Combine(this.directory, name);
        File.WriteAllText(path, text);
        return path;
    }
}
