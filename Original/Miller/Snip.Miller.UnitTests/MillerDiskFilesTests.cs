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

        using TextReader reader = new MillerDiskFiles(true).OpenInput(path);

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
