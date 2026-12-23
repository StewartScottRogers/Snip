using System.Runtime.Versioning;
using Snip.Gdu.Scanner.Windows;

namespace Snip.Gdu.Tui.Actions.Viewing;

/// <summary>What Windows does, in a temporary directory. The words were measured from gdu 6.0.0.</summary>
[TestClass]
[SupportedOSPlatform("windows")]
[OSCondition(OperatingSystems.Windows)]
public sealed class WindowsViewedFilesTests
{
    private readonly string top = Directory.CreateTempSubdirectory("snip-gdu-view-").FullName;
    private readonly WindowsViewedFiles files = new();

    [TestCleanup]
    public void DeleteDirectory() => Directory.Delete(top, recursive: true);

    [TestMethod]
    public void Open_AFile_LetsOthersWriteAndDeleteIt()
    {
        string path = Write("f", "one");

        using Stream content = files.Open(path).Content!;
        File.AppendAllText(path, "two");
        File.Delete(path);

        using StreamReader reader = new(content);
        Assert.AreEqual("onetwo", reader.ReadToEnd());
    }

    [TestMethod]
    public void Open_ANameThatEndsInADot_IsThatFile()
    {
        Write("notes", "another file");
        string path = Write("notes.", "this file");

        using StreamReader reader = new(files.Open(path).Content!);

        Assert.AreEqual("this file", reader.ReadToEnd());
        reader.Dispose();
        File.Delete($@"\\?\{path}");
    }

    [TestMethod]
    public void Open_AMissingFile_IsGosError()
    {
        Assert.AreEqual($@"GetFileAttributesEx {top}\gone: The system cannot find the file specified.", files.Open($@"{top}\gone").Failure);
        Assert.AreEqual(@"GetFileAttributesEx \nosuch\dir\NUL: The system cannot find the path specified.", files.Open(@"\nosuch\dir\NUL").Failure);
        Assert.AreEqual(@"GetFileAttributesEx nosuch\NUL: The system cannot find the path specified.", files.Open(@"nosuch\NUL").Failure);
    }

    [TestMethod]
    public void Open_APathHoldingNul_IsGosError() =>
        Assert.AreEqual($"Stat {top}\0x: invalid argument", files.Open($"{top}\0x").Failure);

    [TestMethod]
    public void Open_AFileInUse_IsGosError()
    {
        string path = Write("f", "one");
        using FileStream user = new(path, FileMode.Open, FileAccess.Read, FileShare.None);

        Assert.AreEqual($"open {path}: The process cannot access the file because it is being used by another process.", files.Open(path).Failure);
    }

    [TestMethod]
    public void Open_ADirectoryOrJunction_IsNoRegularFile()
    {
        string directory = Directory.CreateDirectory(Path.Join(top, "real")).FullName;
        string junction = Path.Join(top, "junction");
        DirectoryJunction.Create(junction, directory);

        Assert.AreSame(ViewedFileOpening.NotRegular, files.Open(directory));
        Assert.AreSame(ViewedFileOpening.NotRegular, files.Open(junction));
        Directory.Delete(junction);
    }

    [TestMethod]
    public void ReadPart_ALockedRegion_IsGosError()
    {
        string path = Write("f", "one");
        using FileStream user = new(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);
        user.Lock(0, 3);
        using ViewedFile file = new(files, path);

        string expected = $"Error reading file: error reading file header: read {path}: The process cannot access the file because another process has locked a portion of the file.";
        Assert.AreEqual(expected, file.ReadPart().OpeningFailure);
        user.Unlock(0, 3);
    }

    [TestMethod]
    public void ReadPart_AFileThatShrinks_EndsThere()
    {
        string path = Write("f", string.Concat(Enumerable.Repeat("line\n", 2000)));
        using ViewedFile file = new(files, path);
        file.ReadPart();

        File.WriteAllText(path, "x");

        ViewedPart part = file.ReadPart();
        Assert.IsTrue(part.IsLast);
        Assert.IsNull(part.ReadFailure);
    }

    private string Write(string name, string content)
    {
        string path = Path.Join(top, name);
        File.WriteAllText($@"\\?\{path}", content);
        return path;
    }
}
