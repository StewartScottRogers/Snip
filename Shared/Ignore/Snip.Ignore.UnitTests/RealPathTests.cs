namespace Snip.Ignore;

[TestClass]
public sealed class RealPathTests
{
    private readonly DiskIgnoreFileSystem disk = new();
    private string root = string.Empty;

    // The temporary directory may itself be below a link, as on macOS.
    [TestInitialize]
    public void CreateDirectory()
    {
        root = disk.FindRealPath(Directory.CreateTempSubdirectory("snip-ignore-").FullName)!;
        Directory.CreateDirectory(Path.Join(root, "Sub", "in"));
    }

    [TestCleanup]
    public void DeleteDirectory() => Directory.Delete(root, recursive: true);

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void FindRealPath_AnotherLetterCaseOnWindows_HasTheNamesOnDisk()
    {
        string plain = root[@"\\?\".Length..];

        Assert.StartsWith(@"\\?\", root);
        Assert.AreEqual(Path.Join(root, "Sub", "in"), disk.FindRealPath(Path.Join(plain, "SUB", "IN")));
        Assert.AreEqual(Path.Join(root, "Sub", "in"), disk.FindRealPath(Path.Join(root, "sub", "In")));
    }

    [TestMethod]
    public void FindRealPath_ThroughLinks_IsTheTargets()
    {
        Directory.CreateSymbolicLink(Path.Join(root, "link"), "Sub");
        Directory.CreateSymbolicLink(Path.Join(root, "second"), "link");

        Assert.AreEqual(Path.Join(root, "Sub"), disk.FindRealPath(Path.Join(root, "second")));
        Assert.AreEqual(Path.Join(root, "Sub", "in"), disk.FindRealPath(Path.Join(root, "second", "in")));
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public void FindRealPath_NothingThereOrALinkToItself_IsNull()
    {
        Directory.CreateSymbolicLink(Path.Join(root, "itself"), "itself");

        Assert.IsNull(disk.FindRealPath(Path.Join(root, "itself")));
        Assert.IsNull(disk.FindRealPath(Path.Join(root, "missing")));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void FindRealPath_ADevice_IsNull() => Assert.IsNull(disk.FindRealPath("NUL"));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void FindRealPath_APathOverTheLengthLimit_IsFound()
    {
        string name = new('n', 200);
        string deep = Path.Join(root, name, name);
        Directory.CreateDirectory(deep);

        Assert.AreEqual(deep, disk.FindRealPath(deep[@"\\?\".Length..].ToUpperInvariant()));
    }

    [TestMethod]
    [DataRow(@"Z:\a", "", @"Z:\a")]
    [DataRow(@"Z:\", "long", @"\\?\Z:\")]
    [DataRow(@"\\host\share\", "long", @"\\?\UNC\host\share\")]
    [DataRow(@"\\?\Z:\", "long", @"\\?\Z:\")]
    public void WithoutLengthLimit_OnlyALongPath_GetsThePrefix(string start, string rest, string expected)
    {
        string end = rest.Length == 0 ? string.Empty : new string('n', 248);

        Assert.AreEqual(expected + end, RealPath.WithoutLengthLimit(start + end));
    }
}
