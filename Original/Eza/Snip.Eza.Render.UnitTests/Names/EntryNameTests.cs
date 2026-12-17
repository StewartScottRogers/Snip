using Snip.Eza.Metadata;
using Snip.Eza.Render.Names;

namespace Snip.Eza.Render.UnitTests.Names;

[TestClass]
public sealed class EntryNameTests
{
    [TestMethod]
    [DataRow("a.txt", "a.txt")]
    [DataRow("src/main.rs", "main.rs")]
    [DataRow("src/", "src")]
    [DataRow("/", "/")]
    public void FileName_Name_IsTheLastComponent(string name, string expected)
    {
        EntryName entry = new(name, EntryKind.File, "/t", "/t");

        Assert.AreEqual(expected, entry.FileName);
    }

    [TestMethod]
    public void IconKindAndClassifyKind_DefaultToKind()
    {
        EntryName entry = new("l", EntryKind.Symlink, "/t/l", "/t/a");

        Assert.AreEqual(EntryKind.Symlink, entry.IconKind);
        Assert.AreEqual(EntryKind.Symlink, entry.ClassifyKind);
        Assert.IsFalse(entry.IsExecutable);
        Assert.IsFalse(entry.IsEmptyDirectory);
    }
}
