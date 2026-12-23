namespace Snip.Miller.Verbs.Output;

/// <summary>Expectations are what Go's <c>filepath.Join</c> gives, seen in mlr 6.24.0's error texts.</summary>
[TestClass]
public sealed class GoFilePathTests
{
    [TestMethod]
    [DataRow("q", "x", "q/x")]
    [DataRow("./q//r/", "x", "q/r/x")]
    [DataRow("q/r/../s", "no/x", "q/s/no/x")]
    [DataRow("q", "../x", "x")]
    [DataRow("q", "../../x", "../x")]
    [DataRow("..", "../x", "../../x")]
    [DataRow("/q", "../../x", "/x")]
    [DataRow("q", "..", ".")]
    public void Join_FolderAndName_CleansThePath(string folder, string name, string expected) =>
        Assert.AreEqual(expected.Replace('/', Path.DirectorySeparatorChar), GoFilePath.Join(folder, name));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("C:/q", "../../x", "C:\\x")]
    [DataRow("C:q", "../../x", "C:..\\x")]
    [DataRow("//server/share", "../x", "\\\\server\\share\\x")]
    [DataRow("q", "../c:/x", ".\\c:\\x")]
    public void Join_WindowsPath_KeepsTheVolumeAndNeverMakesOne(string folder, string name, string expected) =>
        Assert.AreEqual(expected, GoFilePath.Join(folder, name));
}
