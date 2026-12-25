namespace Snip.Fd.Output;

[TestClass]
public sealed class FdPathTextTests
{
    [TestMethod]
    [DataRow(".", "")]
    [DataRow("./", "")]
    [DataRow(".//src", "src")]
    [DataRow(".\\src\\main.rs", "src\\main.rs")]
    [DataRow("a", "a")]
    [DataRow("src/main.rs", "src/main.rs")]
    [DataRow(".env", ".env")]
    [DataRow("../x", "../x")]
    [DataRow("./-f", "./-f")]
    [DataRow(".//-f", ".//-f")]
    [DataRow("./-", "./-")]
    [DataRow("./-d\\g", "./-d\\g")]
    [DataRow("./s\\-k", "s\\-k")]
    [DataRow("-d\\g", "-d\\g")]
    public void StripCurrentDirectory_Path_RemovesOnlyALeadingDotComponentNotFollowedByADash(string path, string expected)
    {
        string stripped = FdPathText.StripCurrentDirectory(path, '\\');

        Assert.AreEqual(expected, stripped);
    }

    [TestMethod]
    [DataRow("src/sub\\lib.rs", "lib.rs")]
    [DataRow("data.json", "data.json")]
    [DataRow("src/..", "src/..")]
    [DataRow("", "")]
    [DataRow("C:x.y", "x.y")]
    [DataRow("C:", "C:")]
    [DataRow("C:..", "C:..")]
    public void Basename_Path_GivesLastComponentOrThePath(string path, string expected)
    {
        string name = FdPathText.Basename(path, '\\');

        Assert.AreEqual(expected, name);
    }

    [TestMethod]
    [DataRow("data.json", '\\', ".")]
    [DataRow("./data.json", '\\', ".")]
    [DataRow("a//b", '\\', "a")]
    [DataRow("C:\\x", '\\', "C:\\")]
    [DataRow("D:/x", '\\', "D:/")]
    [DataRow("ab\\x", '\\', "ab")]
    [DataRow("/x", '/', "/")]
    [DataRow("//x", '/', "/")]
    [DataRow("C:/x", '/', "C:")]
    [DataRow("C:x", '\\', "C:")]
    [DataRow("C:x", '/', ".")]
    [DataRow("C:x\\y", '\\', "C:x")]
    [DataRow("C:..\\y", '\\', "C:..")]
    [DataRow("\\\\localhost\\z$\\Repos", '\\', "\\\\localhost\\z$\\")]
    public void Parent_Path_GivesParentDirectory(string path, char nativeSeparator, string expected)
    {
        string parent = FdPathText.Parent(path, nativeSeparator);

        Assert.AreEqual(expected, parent);
    }

    [TestMethod]
    [DataRow("a.tar.gz", '\\', "a.tar")]
    [DataRow("./src\\main.rs", '\\', "src\\main")]
    [DataRow(".env", '\\', ".env")]
    [DataRow("src/noext", '/', "src/noext")]
    [DataRow("/a.txt", '/', "/a")]
    [DataRow("src/..", '/', "src/..")]
    [DataRow("./..", '/', "..")]
    [DataRow("./-r.txt", '\\', "-r")]
    [DataRow("C:a.txt", '\\', "C:a")]
    [DataRow("C:s\\a.txt", '\\', "C:s\\a")]
    [DataRow("C:\\a.txt", '\\', "C:\\a")]
    [DataRow(".\\-\\q", '\\', "-\\q")]
    public void RemoveExtension_Path_DropsLastExtension(string path, char nativeSeparator, string expected)
    {
        string removed = FdPathText.RemoveExtension(path, nativeSeparator);

        Assert.AreEqual(expected, removed);
    }

    [TestMethod]
    public void BasenameWithoutExtension_Path_GivesStemOfLastComponent()
    {
        string stem = FdPathText.BasenameWithoutExtension("my dir\\a.tar.gz", '\\');

        Assert.AreEqual("a.tar", stem);
    }

    [TestMethod]
    public void ReplaceSeparator_WithAndWithoutSeparator_ReplacesNativeSeparatorOnly()
    {
        Assert.AreEqual("a/b\\c", FdPathText.ReplaceSeparator("a/b\\c", '\\', null));
        Assert.AreEqual("a/bXc", FdPathText.ReplaceSeparator("a/b\\c", '\\', "X"));
        Assert.AreEqual("aXb", FdPathText.ReplaceSeparator("a/b", '/', "X"));
    }

    [TestMethod]
    public void IsSeparator_Characters_AcceptsSlashAndNativeSeparator()
    {
        Assert.IsTrue(FdPathText.IsSeparator('/', '\\'));
        Assert.IsTrue(FdPathText.IsSeparator('\\', '\\'));
        Assert.IsFalse(FdPathText.IsSeparator('\\', '/'));
    }
}
