using Snip.Gdu.Report.Json;
using Snip.Gdu.Scanner;

namespace Snip.Gdu.Tui.Actions.Deletion;

[TestClass]
public sealed class DeletionTargetTests
{
    [TestMethod]
    [DataRow("a.txt", true, true)]
    [DataRow("..a", true, true)]
    [DataRow("", false, false)]
    [DataRow(".", false, false)]
    [DataRow("..", false, false)]
    [DataRow("a/b", false, false)]
    [DataRow("a\0", false, false)]
    [DataRow("a\\b", false, true)]
    [DataRow("c:x", false, true)]
    [DataRow("file:stream", true, true)]
    public void IsEntryName_Name_IsRefusedWhenItCouldLeadElsewhere(string name, bool onWindows, bool elsewhere)
    {
        Assert.AreEqual(onWindows, DeletionTarget.IsEntryName(name, isWindows: true));
        Assert.AreEqual(elsewhere, DeletionTarget.IsEntryName(name, isWindows: false));
    }

    [TestMethod]
    public void Of_ItemOfAScan_GivesItsRootItsNamesAndItsSubdirectories()
    {
        DiskDirectory root = (DiskDirectory)FixtureTree.Scan("/work/t");
        DiskItem directory = root.Children.Single(child => child.Name == "a");
        DiskItem nested = ((DiskDirectory)directory).Children.Single(child => child.Name == "b");

        DeletionTarget target = DeletionTarget.Of(directory, isWindows: false, out string? refusal)!;

        Assert.IsNull(refusal);
        Assert.AreEqual("/work/t", target.Root);
        Assert.AreSequenceEqual(["a"], target.Names);
        Assert.AreSequenceEqual(["b"], target.Subdirectories);
        Assert.AreSequenceEqual(["a", "b"], DeletionTarget.Of(nested, isWindows: false, out _)!.Names);
    }

    [TestMethod]
    public void Of_ScannedRoot_IsRefusedAloneAndBesideOthers()
    {
        DiskItem alone = FixtureTree.Scan("/work/t");
        DiskItem beside = ((DiskDirectory)FixtureTree.Scan("/work/t", "/work/u")).Children[0];

        Assert.IsNull(DeletionTarget.Of(alone, isWindows: false, out string? refusalAlone));
        Assert.IsNull(DeletionTarget.Of(beside, isWindows: false, out string? refusalBeside));
        Assert.AreEqual("a scanned root cannot be removed", refusalAlone);
        Assert.AreEqual("a scanned root cannot be removed", refusalBeside);
    }

    [TestMethod]
    public void Of_ImportedNamesThatLeadElsewhereOnWindows_AreRefused()
    {
        const string Export = """[1,2,{"progname":"gdu"},[{"name":"/r"},[{"name":"..\\up"},{"name":"in.txt","asize":1,"dsize":1}]]]""";
        DiskDirectory badlyNamed = (DiskDirectory)((DiskDirectory)JsonAnalysisReader.Read(Export, windows: false).Root!).Children[0];

        DeletionTarget.Of(badlyNamed, isWindows: true, out string? ownRefusal);
        DeletionTarget.Of(badlyNamed.Children[0], isWindows: true, out string? refusalBelow);

        Assert.AreEqual("the item name is not a single path element", ownRefusal);
        Assert.AreEqual("the item is outside the scanned roots", refusalBelow);
    }
}
