namespace Snip.Gdu.Scanner.Archives;

[TestClass]
public sealed class ArchiveNameTests
{
    [TestMethod]
    [DataRow("a.zip", ArchiveKind.Zip)]
    [DataRow("A.JAR", ArchiveKind.Zip)]
    [DataRow("a.tar", ArchiveKind.Tar)]
    [DataRow(".tar", ArchiveKind.Tar)]
    [DataRow("a.Tar.Gz", ArchiveKind.GzipTar)]
    [DataRow("a.tgz", ArchiveKind.GzipTar)]
    [DataRow("a.tar.bz2", ArchiveKind.NotYetReadableTar)]
    [DataRow("a.tbz2", ArchiveKind.NotYetReadableTar)]
    [DataRow("a.tar.xz", ArchiveKind.NotYetReadableTar)]
    [DataRow("a.txz", ArchiveKind.NotYetReadableTar)]
    [DataRow("a.gz", ArchiveKind.None)]
    [DataRow("zip", ArchiveKind.None)]
    [DataRow("a.zip.txt", ArchiveKind.None)]
    public void KindOf_Name_IsWhatItsEndSays(string name, object kind)
    {
        ArchiveKind actual = ArchiveName.KindOf(name);

        Assert.AreEqual(kind, actual);
    }
}
