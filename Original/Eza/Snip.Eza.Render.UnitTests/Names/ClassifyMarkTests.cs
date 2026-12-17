using Snip.Eza.Metadata;
using Snip.Eza.Render.Names;

namespace Snip.Eza.Render.UnitTests.Names;

[TestClass]
public sealed class ClassifyMarkTests
{
    [TestMethod]
    [DataRow(EntryKind.Directory, false, "/")]
    [DataRow(EntryKind.Symlink, false, "@")]
    [DataRow(EntryKind.Pipe, false, "|")]
    [DataRow(EntryKind.Socket, false, "=")]
    [DataRow(EntryKind.File, true, "*")]
    [DataRow(EntryKind.File, false, "")]
    [DataRow(EntryKind.CharacterDevice, false, "")]
    [DataRow(EntryKind.BlockDevice, true, "")]
    public void For_Kind_ReturnsEzasMark(EntryKind kind, bool isExecutable, string expected)
    {
        string mark = ClassifyMark.For(kind, isExecutable);

        Assert.AreEqual(expected, mark);
    }
}
