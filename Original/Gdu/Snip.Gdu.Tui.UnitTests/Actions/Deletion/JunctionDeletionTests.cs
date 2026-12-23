using Snip.Gdu.Scanner;
using Snip.Gdu.Scanner.Windows;

namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>
/// Deleting and emptying never go through a junction or mounted volume, on scanned temporary directories: <c>in/junction</c>
/// and <c>in/volume</c> lead to <c>out</c>, which holds <c>precious</c> and <c>sub/deep</c>.
/// </summary>
[TestClass]
[OSCondition(OperatingSystems.Windows)]
public sealed class JunctionDeletionTests
{
    private readonly string top = Directory.CreateTempSubdirectory("snip-gdu-delete-junction-").FullName;

    [TestInitialize]
    public void CreateTree()
    {
        Directory.CreateDirectory(PathOf("in"));
        Directory.CreateDirectory(PathOf("out", "sub"));
        File.WriteAllText(PathOf("out", "precious"), "precious");
        File.WriteAllText(PathOf("out", "sub", "deep"), "deep");
        DirectoryJunction.Create(PathOf("in", "junction"), PathOf("out"));
        DirectoryJunction.Create(PathOf("in", "volume"), DirectoryJunction.OnItsVolume(PathOf("out")));
    }

    [TestCleanup]
    public void DeleteTree() => DirectoryJunction.DeleteTree(top);

    [TestMethod]
    [DataRow("junction", false)]
    [DataRow("junction", true)]
    [DataRow("volume", false)]
    [DataRow("volume", true)]
    public async Task Delete_Junction_DeletesTheJunctionAlone(string name, bool inParallel)
    {
        DiskItem junction = Child(await ScanInAsync(), name);

        DeletionOutcome outcome = new ItemDeleter(new WindowsDeletionFiles(), inParallel).Prepare(junction, DeletionMode.Delete)();

        Assert.IsNull(outcome.Failure);
        Assert.IsFalse(Path.Exists(PathOf("in", name)));
        AssertTargetIsUntouched();
    }

    [TestMethod]
    [DataRow("junction")]
    [DataRow("volume")]
    public async Task Empty_Junction_IsRefused(string name)
    {
        DiskItem junction = Child(await ScanInAsync(), name);

        DeletionOutcome outcome = new ItemDeleter(new WindowsDeletionFiles(), inParallel: false).Prepare(junction, DeletionMode.Empty)();

        Assert.AreEqual("only regular files can be emptied", outcome.Failure);
        Assert.IsTrue(Directory.Exists(PathOf("in", name)));
        AssertTargetIsUntouched();
    }

    [TestMethod]
    [DataRow("Delete", false)]
    [DataRow("Delete", true)]
    [DataRow("Empty", false)]
    [DataRow("Empty", true)]
    public async Task Prepare_DirectoryHoldingJunctions_DeletesTheJunctionsAlone(string modeName, bool inParallel)
    {
        DeletionMode mode = Enum.Parse<DeletionMode>(modeName);
        DiskItem directory = await ScanInAsync();

        DeletionOutcome outcome = new ItemDeleter(new WindowsDeletionFiles(), inParallel).Prepare(directory, mode)();

        Assert.IsNull(outcome.Failure);
        Assert.AreEqual(mode == DeletionMode.Empty, Directory.Exists(PathOf("in")));
        Assert.IsFalse(Path.Exists(PathOf("in", "junction")));
        Assert.IsFalse(Path.Exists(PathOf("in", "volume")));
        AssertTargetIsUntouched();
    }

    [TestMethod]
    [DataRow("Delete", "RemoveAll in\\sub\\deep: path escapes from parent")]
    [DataRow("Empty", "statat in\\sub\\deep: path escapes from parent")]
    public async Task Prepare_DirectoryAboveIsAJunctionSinceTheScan_TouchesNothing(string modeName, string expected)
    {
        Directory.CreateDirectory(PathOf("in", "sub"));
        File.WriteAllText(PathOf("in", "sub", "deep"), "scanned");
        DiskItem file = Child(Child(await ScanInAsync(), "sub"), "deep");
        Directory.Delete(PathOf("in", "sub"), recursive: true);
        DirectoryJunction.Create(PathOf("in", "sub"), PathOf("out", "sub"));

        DeletionOutcome outcome = new ItemDeleter(new WindowsDeletionFiles(), inParallel: false).Prepare(file, Enum.Parse<DeletionMode>(modeName))();

        Assert.AreEqual(expected, outcome.Failure);
        AssertTargetIsUntouched();
    }

    // Scans the top, so that "in" is an item below a scanned root.
    private async Task<DiskItem> ScanInAsync()
    {
        DirectoryScanner scanner = new(new SystemScanFileSystem(), IncludeEverythingScanFilter.Instance, new ScanOptions());
        return Child((await scanner.ScanAsync([top], CancellationToken.None)).Root!, "in");
    }

    private void AssertTargetIsUntouched()
    {
        Assert.AreEqual("precious", File.ReadAllText(PathOf("out", "precious")));
        Assert.AreEqual("deep", File.ReadAllText(PathOf("out", "sub", "deep")));
    }

    private string PathOf(params string[] names) => Path.Join([top, .. names]);

    private static DiskItem Child(DiskItem directory, string name) => ((DiskDirectory)directory).Children.Single(child => child.Name == name);
}
