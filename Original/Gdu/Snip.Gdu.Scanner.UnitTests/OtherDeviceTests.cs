using System.Collections.Concurrent;
using Snip.Gdu.Scanner.Filters;

namespace Snip.Gdu.Scanner;

/// <summary>gdu 6.0.0's <c>--no-cross</c> off Windows, measured on btrfs: a subvolume is on another device than the directory that holds it.</summary>
[TestClass]
public sealed class OtherDeviceTests
{
    private sealed class RecordedLog : IScanLog
    {
        public ConcurrentBag<string> Lines { get; } = [];

        public void DirectoryIgnored(string fullPath) => Lines.Add("ignored " + fullPath);

        public void DirectoryOnAnotherDeviceIgnored(string fullPath) => Lines.Add("device " + fullPath);

        public void FileIgnoredByName(string name) => Lines.Add("file " + name);

        public void ReadFailed(string fullPath, string error) => Lines.Add("unread " + fullPath);
    }

    private static InMemoryScanFileSystem Disk() => new InMemoryScanFileSystem()
        .AddDirectory("/t")
        .AddDirectory("/t/same")
        .AddDirectory("/t/same/snapshot")
        .AddDirectory("/t/volume")
        .AddDirectory("/t/.volume")
        .AddDirectory("/t/unknown")
        .AddDirectory("/t/unknown/below")
        .OnDevice("/t", 1)
        .OnDevice("/t/same", 1)
        .OnDevice("/t/same/snapshot", 3)
        .OnDevice("/t/volume", 2)
        .OnDevice("/t/.volume", 2)
        .OnDevice("/t/unknown/below", 4);

    private static async Task<(List<string> Scanned, List<string> Log)> ScanAsync(InMemoryScanFileSystem disk, ScanOptions options, params string[] roots)
    {
        RecordedLog log = new();
        ScanOutcome outcome = await new DirectoryScanner(disk, HiddenDirectoryFilter.Instance, options with { Log = log }).ScanAsync(roots, CancellationToken.None);
        return ([.. PathsBelow((DiskDirectory)outcome.Root!).Order(StringComparer.Ordinal)], [.. log.Lines.Order(StringComparer.Ordinal)]);
    }

    private static IEnumerable<string> PathsBelow(DiskDirectory directory) =>
        directory.Children.OfType<DiskDirectory>().SelectMany(child => PathsBelow(child).Prepend(child.FullPath));

    [TestMethod]
    [DataRow(true, false)]
    [DataRow(false, true)]
    public async Task ScanAsync_LeavingOutOtherDevices_LeavesOutADirectoryOnAnotherThanItsParent(bool noCross, bool otherDevicesOnly)
    {
        (List<string> scanned, List<string> log) = await ScanAsync(Disk(), new ScanOptions { NoCross = noCross, LeaveOutOtherDevices = otherDevicesOnly }, "/t");

        CollectionAssert.AreEqual(new[] { "/t/same", "/t/unknown", "/t/unknown/below" }, scanned);
        CollectionAssert.AreEqual(new[] { "device /t/same/snapshot", "device /t/volume", "ignored /t/.volume" }, log);
    }

    [TestMethod]
    public async Task ScanAsync_Crossing_ScansEveryDevice()
    {
        (List<string> scanned, _) = await ScanAsync(Disk(), new ScanOptions(), "/t");

        CollectionAssert.AreEqual(new[] { "/t/same", "/t/same/snapshot", "/t/unknown", "/t/unknown/below", "/t/volume" }, scanned);
    }

    [TestMethod]
    public async Task ScanAsync_RootsOnOtherDevices_AreScanned()
    {
        (List<string> scanned, List<string> log) = await ScanAsync(Disk(), new ScanOptions { NoCross = true }, "/t/volume", "/t/same/snapshot");

        Assert.HasCount(2, scanned);
        Assert.IsEmpty(log);
    }

    [TestMethod]
    public void MountPointsBelow_MountOfTheRootsOwnDevice_IsNotOne()
    {
        InMemoryScanFileSystem disk = Disk();
        disk.MountPoints.AddRange(["/", "/t/same", "/t/volume", "/t/unknown"]);
        disk.MountedDevices["/t/same"] = 1;
        disk.MountedDevices["/t/volume"] = 2;

        CollectionAssert.AreEqual(new[] { "/t/volume", "/t/unknown" }, ScanRoots.MountPointsBelow(["/t"], disk).ToList());
    }

    [TestMethod]
    [DataRow("/t/unknown", "/t/unknown/below")]
    [DataRow("/gone", "/gone/below")]
    public void MountPointsBelow_RootOfNoKnownDevice_ListsEveryMount(string root, string mount)
    {
        InMemoryScanFileSystem disk = Disk();
        disk.MountPoints.Add(mount);
        disk.MountedDevices[mount] = 1;

        CollectionAssert.AreEqual(new[] { mount }, ScanRoots.MountPointsBelow([root], disk).ToList());
    }
}
