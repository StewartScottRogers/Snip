using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Arguments.UnitTests.Input;

/// <summary>What <c>os.path.exists</c> finds, in a temporary directory each test makes and deletes.</summary>
[TestClass]
public sealed class PythonPathExistenceTests
{
    private string directory = string.Empty;

    [TestInitialize]
    public void CreateFiles()
    {
        directory = Directory.CreateTempSubdirectory("snip-csvkit-exists-").FullName;
        File.WriteAllText(directory + "/a.sql", "select 1");
    }

    [TestCleanup]
    public void DeleteDirectory() => Directory.Delete(directory, recursive: true);

    [TestMethod]
    [DataRow("", true, DisplayName = "A directory")]
    [DataRow("/a.sql", true, DisplayName = "A file")]
    [DataRow("/missing", false, DisplayName = "A missing file")]
    [DataRow("/a.sql\0", false, DisplayName = "A NUL after a file's name")]
    public void Exists_Path_IsWhetherSomethingIsThere(string path, bool expected) =>
        Assert.AreEqual(expected, PythonPathExistence.Exists(directory + path));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Exists_MissingDirectoryBeforeAParentReferenceOnWindows_IsSkipped() =>
        Assert.IsTrue(PythonPathExistence.Exists(directory + "/missing/../a.sql"));

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow("/missing/../a.sql", false, DisplayName = "A missing directory")]
    [DataRow("/a.sql/../a.sql", false, DisplayName = "A file")]
    [DataRow("/dangling", false, DisplayName = "A link to nothing")]
    [DataRow("/link/../a.sql", false, DisplayName = "A link to a directory elsewhere")]
    [DataRow("/link/../far", true, DisplayName = "What is beside that directory")]
    public void Exists_LinkOrParentReferenceOffWindows_IsWhatTheSystemFinds(string path, bool expected)
    {
        Directory.CreateDirectory(directory + "/up/far");
        File.CreateSymbolicLink(directory + "/link", "up/far");
        File.CreateSymbolicLink(directory + "/dangling", "nowhere");

        Assert.AreEqual(expected, PythonPathExistence.Exists(directory + path));
    }
}
