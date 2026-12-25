namespace Snip.Fd.Filters.UnitTests;

[TestClass]
public sealed class TypeFilterTests
{
    [TestMethod]
    [DataRow("f", EntryTypes.File)]
    [DataRow("file", EntryTypes.File)]
    [DataRow("d", EntryTypes.Directory)]
    [DataRow("directory", EntryTypes.Directory)]
    [DataRow("l", EntryTypes.Symlink)]
    [DataRow("symlink", EntryTypes.Symlink)]
    [DataRow("b", EntryTypes.BlockDevice)]
    [DataRow("block-device", EntryTypes.BlockDevice)]
    [DataRow("c", EntryTypes.CharDevice)]
    [DataRow("char-device", EntryTypes.CharDevice)]
    [DataRow("x", EntryTypes.Executable)]
    [DataRow("executable", EntryTypes.Executable)]
    [DataRow("e", EntryTypes.Empty)]
    [DataRow("empty", EntryTypes.Empty)]
    [DataRow("s", EntryTypes.Socket)]
    [DataRow("socket", EntryTypes.Socket)]
    [DataRow("p", EntryTypes.Pipe)]
    [DataRow("pipe", EntryTypes.Pipe)]
    public void TryParseName_KnownName_GivesItsType(string name, EntryTypes expected)
    {
        Assert.IsTrue(TypeFilter.TryParseName(name, out EntryTypes type));
        Assert.AreEqual(expected, type);
    }

    [TestMethod]
    [DataRow("q")]
    [DataRow("F")]
    public void TryParseName_UnknownName_Fails(string name)
    {
        Assert.IsFalse(TypeFilter.TryParseName(name, out _));
    }

    [TestMethod]
    [DataRow(EntryTypes.File, EntryKind.File)]
    [DataRow(EntryTypes.Directory, EntryKind.Directory)]
    [DataRow(EntryTypes.Symlink, EntryKind.Symlink)]
    [DataRow(EntryTypes.BlockDevice, EntryKind.BlockDevice)]
    [DataRow(EntryTypes.CharDevice, EntryKind.CharDevice)]
    [DataRow(EntryTypes.Socket, EntryKind.Socket)]
    [DataRow(EntryTypes.Pipe, EntryKind.Pipe)]
    public void IsMatch_OneKind_KeepsOnlyThatKind(EntryTypes types, EntryKind kind)
    {
        TypeFilter filter = new(types);

        foreach (EntryKind other in Enum.GetValues<EntryKind>())
        {
            Assert.AreEqual(other == kind, filter.IsMatch(FilterEntries.Of(other)), other.ToString());
        }
    }

    [TestMethod]
    public void IsMatch_FileOrDirectory_KeepsBoth()
    {
        TypeFilter filter = new(EntryTypes.File | EntryTypes.Directory);

        Assert.IsTrue(filter.IsMatch(FilterEntries.File("a")));
        Assert.IsTrue(filter.IsMatch(FilterEntries.Directory("d")));
        Assert.IsFalse(filter.IsMatch(FilterEntries.Of(EntryKind.Symlink)));
    }

    [TestMethod]
    public void IsMatch_EmptyAlone_KeepsEmptyFilesAndDirectories()
    {
        TypeFilter filter = new(EntryTypes.Empty);

        Assert.IsTrue(filter.IsMatch(FilterEntries.File("empty.txt")));
        Assert.IsTrue(filter.IsMatch(FilterEntries.Directory("emptydir", empty: true)));
        Assert.IsFalse(filter.IsMatch(FilterEntries.File("big.bin", 2000)));
        Assert.IsFalse(filter.IsMatch(FilterEntries.Directory("full")));
    }

    [TestMethod]
    public void IsMatch_EmptyAndFile_KeepsOnlyEmptyFiles()
    {
        TypeFilter filter = new(EntryTypes.Empty | EntryTypes.File);

        Assert.IsTrue(filter.IsMatch(FilterEntries.File("empty.txt")));
        Assert.IsFalse(filter.IsMatch(FilterEntries.Directory("emptydir", empty: true)));
    }

    [TestMethod]
    public void IsMatch_EmptyAndDirectory_KeepsOnlyEmptyDirectories()
    {
        TypeFilter filter = new(EntryTypes.Empty | EntryTypes.Directory);

        Assert.IsFalse(filter.IsMatch(FilterEntries.File("empty.txt")));
        Assert.IsTrue(filter.IsMatch(FilterEntries.Directory("emptydir", empty: true)));
    }

    [TestMethod]
    public void IsMatch_Executable_KeepsOnlyExecutableFiles()
    {
        TypeFilter filter = new(EntryTypes.Executable);

        Assert.IsTrue(filter.IsMatch(FilterEntries.File("run.exe", executable: true)));
        Assert.IsFalse(filter.IsMatch(FilterEntries.File("a.d")));
        Assert.IsFalse(filter.IsMatch(FilterEntries.Directory("d")));
    }

    [TestMethod]
    public void IsMatch_NoType_KeepsNothing()
    {
        Assert.IsFalse(new TypeFilter(EntryTypes.None).IsMatch(FilterEntries.File("a")));
    }

    [TestMethod]
    [DataRow(EntryTypes.Directory | EntryTypes.Symlink, false)]
    [DataRow(EntryTypes.Empty | EntryTypes.Directory, false)]
    [DataRow(EntryTypes.File, true)]
    [DataRow(EntryTypes.Pipe, true)]
    [DataRow(EntryTypes.Executable, true)]
    [DataRow(EntryTypes.Empty, true)]
    public void NamesMoreThanDirectoriesAndLinks_IsTrueWhenFilesMustBeToldFromSpecialFiles(EntryTypes types, bool expected) =>
        Assert.AreEqual(expected, new TypeFilter(types).NamesMoreThanDirectoriesAndLinks);
}
