namespace Snip.Gdu.Scanner;

/// <summary>The paths of items that keep only their names, as a tree read from a file does.</summary>
[TestClass]
public sealed class TreePathTests
{
    [TestMethod]
    [DataRow("/r", "/r/d/f")]
    [DataRow("/", "/d/f")]
    [DataRow("", "d/f")]
    public void FullPath_ItemJoinedBelowParents_IsTheTopsPathAndTheNames(string top, string expected)
    {
        DiskDirectory root = new(top, Entry(top));
        DiskDirectory directory = new("d", Entry("d")) { ParentPathSeparator = '/' };
        DiskFile file = new("f", Entry("f")) { ParentPathSeparator = '/' };
        root.Add(directory);
        directory.Add(file);

        Assert.AreEqual((top, expected), (root.FullPath, file.FullPath));
    }

    [TestMethod]
    public void FullPath_JoinedItemOutOfItsTree_IsItsName()
    {
        DiskDirectory root = new("/r", Entry("/r"));
        DiskFile file = new("f", Entry("f")) { ParentPathSeparator = '/' };
        root.Add(file);
        root.Remove(file);

        Assert.AreEqual("f", file.FullPath);
    }

    [TestMethod]
    public void Join_NameEndingInTheSeparator_AddsNoOther() => Assert.AreEqual(@"C:\a\b", TreePath.Join(@"C:\", [@"a\", "b"], '\\'));

    private static ScanEntry Entry(string path) => new(path, path, ScanEntryKind.Directory, 0, 0, InMemoryScanFileSystem.Epoch);
}
