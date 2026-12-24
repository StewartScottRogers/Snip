namespace Snip.Gdu;

/// <summary>Expected values are those Go's <c>path/filepath</c> documents, as gdu 6.0.0's temporary file names show them.</summary>
[TestClass]
public sealed class GoFilePathTests
{
    [TestMethod]
    [DataRow("x.json", ".")]
    [DataRow("./x.json", ".")]
    [DataRow("no/x.json", "no")]
    [DataRow("no/", "no")]
    [DataRow("a//b/../c/x", "a/c")]
    [DataRow("a/../../x", "..")]
    [DataRow("../../x", "../..")]
    [DataRow("/x", "/")]
    [DataRow("/../a/x", "/a")]
    public void DirectoryOf_Path_IsClean(string path, string expected) => Assert.AreEqual(Native(expected), GoFilePath.DirectoryOf(path));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("a:b", "a:.")]
    [DataRow(@"q:\x.json", @"q:\")]
    [DataRow("q:/d/x.json", @"q:\d")]
    public void DirectoryOf_PathWithADrive_KeepsTheDrive(string path, string expected) => Assert.AreEqual(expected, GoFilePath.DirectoryOf(path));

    [TestMethod]
    [DataRow("x.json", "x.json")]
    [DataRow("d/x", "x")]
    [DataRow("no/", "no")]
    [DataRow("/", ".")]
    public void NameOf_Path_IsItsLastName(string path, string expected) => Assert.AreEqual(expected, GoFilePath.NameOf(path));

    [TestMethod]
    [DataRow(".", "./x")]
    [DataRow("/", "/x")]
    [DataRow("d", "d/x")]
    public void Join_DirectoryAndName_HasOneSeparatorAndIsNotCleaned(string directory, string expected) =>
        Assert.AreEqual(Native(expected), GoFilePath.Join(Native(directory), "x"));

    private static string Native(string path) => path.Replace('/', Path.DirectorySeparatorChar);
}
