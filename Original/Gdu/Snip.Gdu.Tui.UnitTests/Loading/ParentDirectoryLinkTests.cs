using Snip.Gdu.Scanner;
using Snip.Gdu.Scanner.Windows;

namespace Snip.Gdu.Tui.Loading;

/// <summary>
/// <c>--collapse-path</c> and <c>browse-parent-dirs</c> on temporary directories with links that lead back up: <c>a/b</c> holds only a
/// link to the temporary directory itself (and, in a second run on Windows, a junction to it), and <c>a</c> only <c>b</c>.
/// </summary>
[TestClass]
public sealed class ParentDirectoryLinkTests
{
    private readonly string top = Directory.CreateTempSubdirectory("snip-gdu-parent-loop-").FullName;

    /// <summary>Gets whether the link back up is a junction: only Windows has them.</summary>
    public static IEnumerable<object[]> Ways => (OperatingSystem.IsWindows() ? new[] { false, true } : [false]).Select(isJunction => new object[] { isJunction });

    [TestCleanup]
    public void DeleteTree() => DirectoryJunction.DeleteTree(top);

    [TestMethod]
    [DynamicData(nameof(Ways))]
    public void Press_UpFromAChainThatLinksBackAbove_ListsItWithoutFollowingTheLink(bool isJunction)
    {
        Directory.CreateDirectory(Path.Join(top, "a", "b"));
        string link = Path.Join(top, "a", "b", "back");
        if (isJunction && OperatingSystem.IsWindows())
        {
            DirectoryJunction.Create(link, top);
        }
        else
        {
            Directory.CreateSymbolicLink(link, top);
        }

        SessionDriver driver = new(new GduTuiOptions { CollapsePaths = true, BrowsesAboveRoot = true, DirectorySeparator = Path.DirectorySeparatorChar });
        driver.Session.NewScan = paths => new ScanTreeLoad(filter => Scan(filter, paths[0]), IncludeEverythingScanFilter.Instance, paths);
        driver.Session.List(new TreeLoadResult(Scan(IncludeEverythingScanFilter.Instance, Path.Join(top, "a")).Root, null));

        driver.Type("h").FinishWork();

        char separator = Path.DirectorySeparatorChar;
        Assert.AreEqual(top, driver.Session.Browser.CurrentPath);
        Assert.EndsWith($"/a{separator}b", driver.Rows(columns: 200)[2]);
        Assert.IsEmpty(((DiskDirectory)driver.Session.Browser.SelectedItem!).Children.OfType<DiskDirectory>());
    }

    private static ScanOutcome Scan(IScanFilter filter, string path) =>
        new DirectoryScanner(new SystemScanFileSystem(), filter, new ScanOptions()).ScanAsync([path], CancellationToken.None).GetAwaiter().GetResult();
}
