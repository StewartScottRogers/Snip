using System.Text;

namespace Snip.Ignore;

/// <summary>Pins which files are read as named by the caller, so that a named pipe there is read, and which as found (ADR-0383).</summary>
[TestClass]
public sealed class NamedIgnoreFileTests
{
    [TestMethod]
    [DataRow("/global", "/system", "found config|named global|found .gitconfig|found config|named system")]
    [DataRow(null, "", "found config|found .gitconfig|found config|found gitconfig")]
    public void Locate_ConfigurationFiles_OnlyTheTwoThatAVariableNamesAreNamed(string? gitConfigGlobal, string? gitConfigSystem, string expected)
    {
        RecordingFileSystem files = new();

        GitGlobalExcludesFile.Locate(files, Path.GetFullPath("/w"), "/h", "/x", gitConfigGlobal, gitConfigSystem, repositoryConfiguration: "/w/.git/config");

        Assert.AreEqual(expected, string.Join('|', files.Reads));
    }

    [TestMethod]
    public void OpenRoot_IgnoreFiles_OnlyTheExplicitOnesAreNamed()
    {
        RecordingFileSystem files = new();
        IgnoreOptions options = new() { UseParentDirectories = false, GlobalGitIgnoreFile = "/global", ExplicitIgnoreFiles = ["explicit"], RequireGitRepository = false };

        IgnoreDirectory.OpenRoot(options, files, Path.GetFullPath("/w"), Path.GetFullPath("/w"));

        CollectionAssert.AreEqual(new[] { "named explicit" }, files.Reads.Where(read => read.StartsWith("named", StringComparison.Ordinal)).ToArray());
        CollectionAssert.IsSubsetOf(new[] { "found global", "found .gitignore", "found .ignore" }, files.Reads);
    }

    [TestMethod]
    public void ReadNamedFile_FileSystemWithoutItsOwn_ReadsAsFound()
    {
        IIgnoreFileSystem files = new FakeIgnoreFileSystem().File("/a", "x");

        Assert.AreEqual("x", Encoding.UTF8.GetString(files.ReadNamedFile("/a")!));
        Assert.IsNull(files.ReadNamedFile("/b"));
    }

    private sealed class RecordingFileSystem : IIgnoreFileSystem
    {
        public List<string> Reads { get; } = [];

        public bool Exists(string path) => false;

        public byte[]? ReadFile(string path)
        {
            Reads.Add("found " + Path.GetFileName(path));
            return null;
        }

        public byte[]? ReadNamedFile(string path)
        {
            Reads.Add("named " + Path.GetFileName(path));
            return null;
        }
    }
}
