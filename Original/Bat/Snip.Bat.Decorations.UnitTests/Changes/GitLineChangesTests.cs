using System.Text;
using Snip.Bat.Decorations.Changes;

namespace Snip.Bat.Decorations.Tests.Changes;

/// <summary>Pins GitLineChanges to bat 0.27.0's change markers, measured in temporary repositories.</summary>
[TestClass]
public sealed class GitLineChangesTests
{
    private const string TenLines = "l1\nl2\nl3\nl4\nl5\nl6\nl7\nl8\nl9\nl10\n";

    [TestMethod]
    public void Read_ModifiedTrackedFile_MarksAddedModifiedAndRemovedLinesAsBat()
    {
        GitFixture fixture = new();
        fixture.Track("f.txt", TenLines);
        fixture.AddWorkingFile("f.txt", "l2\nl3x\nl4\nnew\nl5\nl6\nl8\nl9\nl10\n");

        IReadOnlyDictionary<int, LineChange>? changes = GitLineChanges.Read(fixture.WorkingPath("f.txt"), fixture.Files);

        Assert.AreEqual("1:RemovedAbove 2:Modified 4:Added 6:RemovedBelow", Describe(changes));
    }

    [TestMethod]
    public void Read_FileInSubdirectory_FindsTheRepositoryAbove()
    {
        GitFixture fixture = new();
        fixture.Track("sub/s.txt", "q\n");
        fixture.AddWorkingFile("sub/s.txt", "q\nz\n");

        Assert.AreEqual("2:Added", Describe(GitLineChanges.Read(fixture.WorkingPath("sub/s.txt"), fixture.Files)));
    }

    [TestMethod]
    public void Read_UntrackedFile_HasNoChanges()
    {
        GitFixture fixture = new();
        fixture.Track("f.txt", "a\n");
        fixture.AddWorkingFile("u.txt", "x\n");

        Assert.AreEqual(string.Empty, Describe(GitLineChanges.Read(fixture.WorkingPath("u.txt"), fixture.Files)));
    }

    [TestMethod]
    public void Read_RepositoryWithoutIndex_HasNoChanges()
    {
        GitFixture fixture = new();
        fixture.AddWorkingFile("u.txt", "x\n");

        Assert.AreEqual(string.Empty, Describe(GitLineChanges.Read(fixture.WorkingPath("u.txt"), fixture.Files)));
    }

    [TestMethod]
    public void Read_FileOutsideAnyRepository_IsNull()
    {
        FakeGitRepositoryFiles files = new();
        string path = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "snip-no-repository", "o.txt"));
        files.Add(path, GitFixture.Ascii("a\n"));

        Assert.IsNull(GitLineChanges.Read(path, files));
    }

    [TestMethod]
    public void Read_MissingFile_IsNull()
    {
        GitFixture fixture = new();

        Assert.IsNull(GitLineChanges.Read(fixture.WorkingPath("missing.txt"), fixture.Files));
    }

    [TestMethod]
    public void Read_IndexNamesMissingObject_IsNull()
    {
        GitFixture fixture = new();
        fixture.WriteIndex(2, ("f.txt", new string('a', 40), 0));
        fixture.AddWorkingFile("f.txt", "x\n");

        Assert.IsNull(GitLineChanges.Read(fixture.WorkingPath("f.txt"), fixture.Files));
    }

    [TestMethod]
    public void Read_IndexNamesTree_IsNull()
    {
        GitFixture fixture = new();
        string tree = fixture.AddLooseObject("tree", []);
        fixture.WriteIndex(2, ("f.txt", tree, 0));
        fixture.AddWorkingFile("f.txt", "x\n");

        Assert.IsNull(GitLineChanges.Read(fixture.WorkingPath("f.txt"), fixture.Files));
    }

    [TestMethod]
    public void Read_CorruptIndex_IsNull()
    {
        GitFixture fixture = new();
        fixture.Files.Add(Path.Combine(fixture.GitDirectory, "index"), GitFixture.Ascii("not an index"));
        fixture.AddWorkingFile("f.txt", "x\n");

        Assert.IsNull(GitLineChanges.Read(fixture.WorkingPath("f.txt"), fixture.Files));
    }

    [TestMethod]
    public void Read_GitFileNamesAPathWithANul_IsNull()
    {
        FakeGitRepositoryFiles files = new();
        string directory = Path.GetFullPath("work");
        files.Add(Path.Combine(directory, ".git"), GitFixture.Ascii("gitdir: a\0b\n"));
        files.Add(Path.Combine(directory, "f.txt"), GitFixture.Ascii("x\n"));

        Assert.IsNull(GitLineChanges.Read(Path.Combine(directory, "f.txt"), files));
    }

    [TestMethod]
    public void Read_RepositoryAtTheRootOfADrive_FindsTheFileInTheIndex()
    {
        GitFixture fixture = new(Path.GetPathRoot(Path.GetFullPath("work")));
        fixture.Track("f.txt", "a\n");
        fixture.AddWorkingFile("f.txt", "b\n");

        Assert.AreEqual("1:Modified", Describe(GitLineChanges.Read(fixture.WorkingPath("f.txt"), fixture.Files)!));
    }

    [TestMethod]
    public void Read_NullFiles_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => GitLineChanges.Read("f.txt", null!));
    }

    [TestMethod]
    [DataRow("a\r\nb\nc\nx\nx\nd\n{\n}\n", "a\nb \nc\nx\nx\nx\nd\n{\n}\n{\n}\n", "2:Modified 6:Added 10:Added 11:Added")]
    [DataRow("a\r\nb\nc\nx\nx\nd\n{\n}\n", "a\r\nb\nc\nx\nd\n{\n}\n", "4:RemovedBelow")]
    [DataRow("a\r\nb\nc\nx\nx\nd\n{\n}\n", "a\r\nb\nc\nx\nx\nd\n{\n}", "")]
    [DataRow("a\nb\n", "a\r\nbb\n", "2:Modified")]
    [DataRow("a\nb\n", "a\r\nb\r\n", "")]
    [DataRow("a\nb\n", "", "1:RemovedAbove")]
    [DataRow("", "a\nb\n", "1:Added 2:Added")]
    [DataRow("a\r", "a", "1:Modified")]
    [DataRow("a\nb\na\nb\na\nb\n", "a\nb\nZ\na\nb\n", "3:Modified")]
    [DataRow("c\na\nb\na\nb\nd\n", "c\na\nb\nd\n", "3:RemovedBelow")]
    [DataRow("x\na\nb\nx\n", "a\nb\nx\nx\n", "1:RemovedAbove 4:Added")]
    public void Compare_Texts_MarksLinesAsBat(string indexed, string working, string expected)
    {
        Assert.AreEqual(expected, Describe(GitLineChanges.Compare(GitFixture.Ascii(indexed), GitFixture.Ascii(working))));
    }

    [TestMethod]
    [DataRow("a\0\n", "b\n")]
    [DataRow("a\n", "b\0\n")]
    public void Compare_BinaryContent_HasNoChanges(string indexed, string working)
    {
        Assert.AreEqual(string.Empty, Describe(GitLineChanges.Compare(GitFixture.Ascii(indexed), GitFixture.Ascii(working))));
    }

    [TestMethod]
    public void Compare_NulPastTheBinaryProbe_IsText()
    {
        byte[] working = [.. Enumerable.Repeat((byte)'a', 8000), (byte)'\n', 0, (byte)'\n'];

        Assert.AreEqual("1:Added 2:Added", Describe(GitLineChanges.Compare([], working)));
    }

    [TestMethod]
    public void Compare_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => GitLineChanges.Compare(null!, []));
        Assert.ThrowsExactly<ArgumentNullException>(() => GitLineChanges.Compare([], null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => GitLineChanges.FromHunks(null!));
    }

    [TestMethod]
    public void FromHunks_LaterHunkOverwritesALine()
    {
        IReadOnlyDictionary<int, LineChange> changes = GitLineChanges.FromHunks([new DiffHunk(1, 1, 1, 1), new DiffHunk(3, 1, 1, 0)]);

        Assert.AreEqual("1:RemovedBelow", Describe(changes));
    }

    internal static string Describe(IReadOnlyDictionary<int, LineChange>? changes)
    {
        Assert.IsNotNull(changes);
        StringBuilder text = new();
        foreach (KeyValuePair<int, LineChange> change in changes.OrderBy(pair => pair.Key))
        {
            text.Append(text.Length > 0 ? " " : string.Empty).Append($"{change.Key}:{change.Value}");
        }

        return text.ToString();
    }
}
