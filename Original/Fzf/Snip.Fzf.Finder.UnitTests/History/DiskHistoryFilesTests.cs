namespace Snip.Fzf.Finder.History;

/// <summary>Works only in a temporary directory; every message was measured with fzf 0.76.0 (2026-12-21).</summary>
[TestClass]
public sealed class DiskHistoryFilesTests
{
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-fzf-history-");
    private readonly DiskHistoryFiles files = new();

    [TestCleanup]
    public void DeleteDirectory() => directory.Delete(recursive: true);

    [TestMethod]
    public void Write_ThenRead_GivesTheBytesBack()
    {
        string path = PathOf("h");
        files.Write(path, "longer than the next"u8.ToArray());
        files.Write(path, "one\n"u8.ToArray());

        CollectionAssert.AreEqual("one\n"u8.ToArray(), files.Read(path));
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Write_AMissingFileOffWindows_IsOnlyForItsOwner()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        string path = PathOf("h");

        files.Write(path, []);

        Assert.AreEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(path));
    }

    [TestMethod]
    public void Read_MissingFileOrFolderOrNoPath_IsNull()
    {
        Assert.IsNull(files.Read(PathOf("h")));
        Assert.IsNull(files.Read(Path.Combine(directory.FullName, "nope", "h")));
        Assert.IsNull(files.Read(string.Empty));
    }

    [TestMethod]
    public void Read_AFolder_SaysSo()
    {
        FzfHistoryException error = Assert.ThrowsExactly<FzfHistoryException>(() => files.Read(directory.FullName));

        Assert.AreEqual($"invalid history file: read {directory.FullName}: {(OperatingSystem.IsWindows() ? "Incorrect function." : "is a directory")}", error.Message);
    }

    [TestMethod]
    public void Read_APathWithNul_IsAnInvalidArgument() =>
        Assert.AreEqual("invalid history file: open a\0b: invalid argument", Assert.ThrowsExactly<FzfHistoryException>(() => files.Read("a\0b")).Message);

    [TestMethod]
    public void Write_InAMissingFolderOrNoPath_SaysNotFound()
    {
        string path = Path.Combine(directory.FullName, "nope", "h");

        FzfHistoryException inFolder = Assert.ThrowsExactly<FzfHistoryException>(() => files.Write(path, []));
        FzfHistoryException noPath = Assert.ThrowsExactly<FzfHistoryException>(() => files.Write(string.Empty, []));

        bool isWindows = OperatingSystem.IsWindows();
        Assert.AreEqual($"invalid history file: open {path}: {(isWindows ? "The system cannot find the path specified." : "no such file or directory")}", inFolder.Message);
        Assert.AreEqual($"invalid history file: open : {(isWindows ? "The system cannot find the file specified." : "no such file or directory")}", noPath.Message);
    }

    [TestMethod]
    public void Write_AFolder_IsRefused() =>
        Assert.ThrowsExactly<FzfHistoryException>(() => files.Write(directory.FullName, []));

    private string PathOf(string name) => Path.Combine(directory.FullName, name);
}
