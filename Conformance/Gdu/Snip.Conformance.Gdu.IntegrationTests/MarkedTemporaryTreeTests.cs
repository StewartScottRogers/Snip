using Snip.Gdu.Scanner.Windows;

namespace Snip.Conformance.Gdu;

/// <summary>The guard of <see cref="GduDeletingScreen"/>'s keys that delete.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MarkedTemporaryTreeTests
{
    [TestMethod]
    public void RefusalToDeleteIn_TheMarkedTree_IsNull()
    {
        using MarkedTemporaryTree tree = CreateWithTree();

        Assert.IsNull(tree.RefusalToDeleteIn(tree.TreePath));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("..")]
    [DataRow("tree/..")]
    [DataRow("tree/sub")]
    [DataRow("tree/../tree")]
    public void RefusalToDeleteIn_AnyOtherListedPath_Refuses(string relative)
    {
        using MarkedTemporaryTree tree = CreateWithTree();
        Directory.CreateDirectory(Path.Combine(tree.TreePath, "sub"));

        Assert.IsNotNull(tree.RefusalToDeleteIn(Path.Combine(tree.RootPath, relative)));
    }

    [TestMethod]
    public void RefusalToDeleteIn_TheTreeOfAnotherMarkedDirectory_Refuses()
    {
        using MarkedTemporaryTree tree = CreateWithTree();
        using MarkedTemporaryTree other = CreateWithTree();

        Assert.IsNotNull(tree.RefusalToDeleteIn(other.TreePath));
    }

    [TestMethod]
    public void RefusalToDeleteIn_NoTreeYet_Refuses()
    {
        using MarkedTemporaryTree tree = MarkedTemporaryTree.Create();

        Assert.IsNotNull(tree.RefusalToDeleteIn(tree.TreePath));
    }

    [TestMethod]
    public void RefusalToDeleteIn_MarkerGone_Refuses()
    {
        using MarkedTemporaryTree tree = CreateWithTree();
        File.Delete(tree.MarkerPath);

        Assert.IsNotNull(tree.RefusalToDeleteIn(tree.TreePath));
    }

    [TestMethod]
    public void RefusalToDeleteIn_MarkerOfAnother_Refuses()
    {
        using MarkedTemporaryTree tree = CreateWithTree();
        File.WriteAllText(tree.MarkerPath, "not the token");

        Assert.IsNotNull(tree.RefusalToDeleteIn(tree.TreePath));
    }

    [TestMethod]
    public void RefusalToDeleteIn_LinkDeepInTheTree_RefusesAndDisposingLeavesWhatItLeadsTo()
    {
        using MarkedTemporaryTree outside = CreateWithTree();
        string kept = Path.Combine(outside.TreePath, "kept.txt");
        File.WriteAllText(kept, "kept");
        using (MarkedTemporaryTree tree = CreateWithTree())
        {
            Directory.CreateDirectory(Path.Combine(tree.TreePath, "sub"));
            Link(Path.Combine(tree.TreePath, "sub", "out"), outside.TreePath);

            Assert.IsNotNull(tree.RefusalToDeleteIn(tree.TreePath));
        }

        Assert.AreEqual("kept", File.ReadAllText(kept));
    }

    [TestMethod]
    public void RefusalToDeleteIn_TreeThatIsALink_Refuses()
    {
        using MarkedTemporaryTree outside = CreateWithTree();
        using MarkedTemporaryTree tree = MarkedTemporaryTree.Create();
        Link(tree.TreePath, outside.TreePath);

        Assert.IsNotNull(tree.RefusalToDeleteIn(tree.TreePath));
    }

    [TestMethod]
    public void Dispose_Tree_DeletesTheTemporaryDirectory()
    {
        MarkedTemporaryTree tree = CreateWithTree();
        File.WriteAllText(Path.Combine(tree.TreePath, "a.txt"), "a");

        tree.Dispose();

        Assert.IsFalse(Directory.Exists(tree.RootPath));
    }

    internal static MarkedTemporaryTree CreateWithTree()
    {
        MarkedTemporaryTree tree = MarkedTemporaryTree.Create();
        Directory.CreateDirectory(tree.TreePath);
        return tree;
    }

    // A junction on Windows, where a symbolic link needs a right most users lack.
    internal static void Link(string path, string target)
    {
        if (OperatingSystem.IsWindows())
        {
            DirectoryJunction.Create(path, target);
        }
        else
        {
            Directory.CreateSymbolicLink(path, target);
        }
    }
}
