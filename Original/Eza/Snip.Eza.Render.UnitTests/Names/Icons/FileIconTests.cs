using Snip.Eza.Metadata;
using Snip.Eza.Render.Names.Icons;

namespace Snip.Eza.Render.UnitTests.Names.Icons;

[TestClass]
public sealed class FileIconTests
{
    [TestMethod]
    [DataRow("a.txt", "\uF15C")]
    [DataRow("f.TXT", "\uF15C")]
    [DataRow("f.Md", "\uF48A")]
    [DataRow("f.tar.gz", "\uF410")]
    [DataRow("run.exe", "\uEBC4")]
    [DataRow("Cargo.toml", "\uE68B")]
    [DataRow("cargo.toml", "\uE6B2")]
    [DataRow("README.md", "\U000F00BA")]
    [DataRow("README", "\U000F00BA")]
    [DataRow("readme", "\U000F086F")]
    [DataRow("Makefile", "\uE673")]
    [DataRow("MAKEFILE", "\U000F086F")]
    [DataRow("LICENSE", "\uF02D")]
    [DataRow(".gitignore", "\U000F02A2")]
    [DataRow(".GITIGNORE", "\uF15B")]
    [DataRow("Gruntfile.js", "\uE74E")]
    [DataRow("gruntfile.js", "\uE611")]
    [DataRow("x.unknownzz", "\uF15B")]
    [DataRow(".hidden", "\uF15B")]
    [DataRow("b!x", "\U000F086F")]
    [DataRow("Directory.Build.props", "\uF15B")]
    [DataRow("Get-UpstreamBinaries.ps1", "\uEBC7")]
    public void For_File_ReturnsMeasuredIcon(string fileName, string expected)
    {
        string icon = FileIcon.For(EntryKind.File, fileName, isEmptyDirectory: false);

        Assert.AreEqual(expected, icon);
    }

    [TestMethod]
    [DataRow(".git", false, "\uE5FB")]
    [DataRow(".GIT", false, FileIcon.Directory)]
    [DataRow("node_modules", true, "\uE5FA")]
    [DataRow("src", false, "\U000F08DE")]
    [DataRow("SRC", false, FileIcon.Directory)]
    [DataRow("Documents", false, "\U000F0C82")]
    [DataRow("full", false, FileIcon.Directory)]
    [DataRow("dir", true, FileIcon.EmptyDirectory)]
    public void For_Directory_ReturnsMeasuredIcon(string fileName, bool isEmpty, string expected)
    {
        string icon = FileIcon.For(EntryKind.Directory, fileName, isEmpty);

        Assert.AreEqual(expected, icon);
    }

    [TestMethod]
    public void For_BrokenSymlink_IsIconedByName()
    {
        string icon = FileIcon.For(EntryKind.Symlink, "broken", isEmptyDirectory: false);

        Assert.AreEqual(FileIcon.FileWithoutExtension, icon);
    }

    [TestMethod]
    public void For_NullName_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FileIcon.For(EntryKind.File, null!, isEmptyDirectory: false));
    }
}
