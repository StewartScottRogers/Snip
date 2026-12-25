using System.Runtime.InteropServices;

namespace Snip.UnixPaths;

/// <summary>Real files, links and directories of Linux and macOS. Coverage is measured on Windows, where these do not run; CI runs them on both.</summary>
[TestClass]
[OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
public sealed class UnixFilesTests : IDisposable
{
    private const int NoSuchFile = 2;
    private const int NotADirectory = 20;

    private readonly string _root = Directory.CreateTempSubdirectory("snip-unix-paths-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [TestMethod]
    public void NamesIn_Directory_GivesEveryNameWithItsType()
    {
        File.WriteAllText(PathOf(".file"), "x");
        Directory.CreateDirectory(PathOf("directory"));
        File.CreateSymbolicLink(PathOf("link"), ".file");

        UnixEntryName[] names = [.. UnixFiles.NamesIn(_root).OrderBy(entry => entry.Name, StringComparer.Ordinal)];

        CollectionAssert.AreEqual(new[] { ".file", "directory", "link" }, names.Select(entry => entry.Name).ToArray());
        CollectionAssert.AreEqual(new[] { false, true, false }, names.Select(entry => entry.IsDirectory).ToArray());
        CollectionAssert.AreEqual(new[] { false, false, true }, names.Select(entry => entry.IsLink).ToArray());
        CollectionAssert.AreEquivalent(names.Select(entry => PathOf(entry.Name)).ToArray(), PathFiles.EntriesOf(_root));
    }

    [TestMethod]
    public void IsEmptyDirectory_Directory_TellsWhetherItHoldsAnything()
    {
        Assert.IsTrue(PathFiles.IsEmptyDirectory(_root));

        File.WriteAllText(PathOf(".file"), "x");

        Assert.IsFalse(PathFiles.IsEmptyDirectory(_root));
        Assert.ThrowsExactly<DirectoryNotFoundException>(() => PathFiles.IsEmptyDirectory(PathOf("none\uDCFF")));
    }

    [TestMethod]
    public void NamesIn_NotThereOrAFile_ThrowsWithTheSystemsNumber()
    {
        File.WriteAllText(PathOf("file"), "x");

        Assert.AreEqual(NoSuchFile, Assert.ThrowsExactly<DirectoryNotFoundException>(() => UnixFiles.NamesIn(PathOf("none\uDCFF"))).HResult);
        Assert.AreEqual(NotADirectory, Assert.ThrowsExactly<IOException>(() => UnixFiles.NamesIn(PathOf("file"))).HResult);
    }

    [TestMethod]
    public void ReadLinkText_LongTextOfAnyBytes_IsWholeAndNullForWhatIsNoLink()
    {
        string text = new string('n', 600) + "\uDCFF";
        Link(PathOf("link"), text);

        Assert.AreEqual(text, UnixFiles.ReadLinkText(PathOf("link")));
        Assert.IsNull(UnixFiles.ReadLinkText(_root));
        Assert.IsNull(UnixFiles.ReadLinkText(PathOf("none")));
    }

    [TestMethod]
    public void WorkingDirectory_InUtf8_IsWhatDotNetGives()
    {
        Assert.AreEqual(Directory.GetCurrentDirectory(), UnixFiles.WorkingDirectory());
        Assert.AreEqual(Path.GetFullPath("a/../b\uDCFF"), PathFiles.FullPath("a/../b\uDCFF"));
    }

    [TestMethod]
    public void ReadAllBytes_NameThatIsNotUtf8_NeverReadsTheFileNamedWithTheReplacementCharacter()
    {
        File.WriteAllText(PathOf("f\uFFFD"), "beside");

        Assert.AreEqual(NoSuchFile, Assert.ThrowsExactly<IOException>(() => PathFiles.ReadAllBytes(PathOf("f\uDCFF"))).HResult);
        CollectionAssert.AreEqual("beside"u8.ToArray(), PathFiles.ReadAllBytes(PathOf("f\uFFFD")));
        using FileStream file = UnixFiles.OpenFile(PathOf("f\uFFFD"));
        Assert.AreEqual(6, file.Length);
    }

    private static void Link(string path, string text) =>
        Assert.AreEqual(0, OperatingSystem.IsMacOS()
            ? MacLink(PathBytes.NullTerminated(text), PathBytes.NullTerminated(path))
            : LinuxLink(PathBytes.NullTerminated(text), PathBytes.NullTerminated(path)));

    [DllImport("libc.so.6", EntryPoint = "symlink")]
    private static extern int LinuxLink(byte[] target, byte[] path);

    [DllImport("/usr/lib/libSystem.B.dylib", EntryPoint = "symlink")]
    private static extern int MacLink(byte[] target, byte[] path);

    private string PathOf(string name) => Path.Join(_root, name);
}
