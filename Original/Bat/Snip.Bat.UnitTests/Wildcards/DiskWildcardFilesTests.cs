using Snip.Gdu.Scanner.Windows;

namespace Snip.Bat.Wildcards;

[TestClass]
public sealed class DiskWildcardFilesTests
{
    private readonly string directory = Directory.CreateTempSubdirectory("snip-view-").FullName;

    [TestCleanup]
    public void DeleteDirectory() => DirectoryJunction.DeleteTree(directory);

    [TestMethod]
    public void EveryQuestion_FilesAndDirectories_IsAnswered()
    {
        DiskWildcardFiles files = new();
        File.WriteAllText(Path.Combine(directory, ".file"), string.Empty);
        Directory.CreateDirectory(Path.Combine(directory, "folder"));

        CollectionAssert.AreEquivalent(new WildcardEntry[] { new(".file", false), new("folder", true) }, files.List(directory)!.ToArray());
        Assert.IsNull(files.List(Path.Combine(directory, "missing")));
        Assert.IsTrue(files.Exists(Path.Combine(directory, ".file")));
        Assert.IsFalse(files.Exists(Path.Combine(directory, "missing")));
        Assert.IsTrue(files.IsDirectory(Path.Combine(directory, "folder")));
        Assert.IsFalse(files.IsDirectory(Path.Combine(directory, ".file")));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void List_Junctions_AreDirectoriesWhenTheyLeadToOne()
    {
        Directory.CreateDirectory(Path.Combine(directory, "folder"));
        DirectoryJunction.Create(Path.Combine(directory, "good"), Path.Combine(directory, "folder"));
        DirectoryJunction.Create(Path.Combine(directory, "dangling"), Path.Combine(directory, "missing"));
        DirectoryJunction.Create(Path.Combine(directory, "circle"), Path.Combine(directory, "circle"));

        CollectionAssert.AreEquivalent(
            new WildcardEntry[] { new("folder", true), new("good", true), new("dangling", false), new("circle", false) },
            new DiskWildcardFiles().List(directory)!.ToArray());
    }
}
