using Snip.Gdu.Scanner.Unix;

namespace Snip.Gdu.Scanner.ExclusiveUsage;

[TestClass]
public sealed class SharedUsageMeterTests
{
    private const uint RegularFile = 0x81A4;

    private static readonly UnixFileStatus File = new(70, 1, 1, 5000, 16) { Mode = RegularFile };

    [TestMethod]
    public void Measure_RegularFile_GivesTheSplit()
    {
        FakeSplitReader splits = new();

        Assert.AreEqual(new UsageSplit(8000, 192), Meter(File, splits).Measure("/f", 8192));
        Assert.AreEqual("/f:8192", splits.Asked.Single());
    }

    /// <summary>A named pipe, a character device, a block device, a socket, a link and a directory; and a file macOS compressed.</summary>
    [TestMethod]
    [DataRow(0x11A4u, 0u)]
    [DataRow(0x21A4u, 0u)]
    [DataRow(0x61A4u, 0u)]
    [DataRow(0xC1A4u, 0u)]
    [DataRow(0xA1FFu, 0u)]
    [DataRow(0x41EDu, 0u)]
    [DataRow(RegularFile, 0x20u)]
    public void Measure_AnythingElse_IsNeverAskedAbout(uint mode, uint flags)
    {
        FakeSplitReader splits = new();

        Assert.IsNull(Meter(File with { Mode = mode, Flags = flags }, splits).Measure("/f", 8192));
        Assert.IsNull(Meter(File, splits).Measure("/gone", 8192));
        Assert.IsEmpty(splits.Asked);
    }

    [TestMethod]
    public void Measure_FileSystemThatCannot_IsAskedOnce()
    {
        FakeSplitReader splits = new() { Cannot = true };
        FakeUnixFileStatusReader statuses = new FakeUnixFileStatusReader().Add("/a", File).Add("/b", File).Add("/other", File with { Device = 71 });
        SharedUsageMeter meter = new(statuses, splits);

        Assert.IsNull(meter.Measure("/a", 1));
        Assert.IsNull(meter.Measure("/b", 1));
        Assert.IsNull(meter.Measure("/other", 1));

        Assert.AreEqual("/a:1 /other:1", string.Join(' ', splits.Asked));
    }

    private static SharedUsageMeter Meter(UnixFileStatus status, FakeSplitReader splits) => new(new FakeUnixFileStatusReader().Add("/f", status), splits);

    private sealed class FakeSplitReader : IUsageSplitReader
    {
        public bool Cannot { get; init; }

        public List<string> Asked { get; } = [];

        public UsageSplit? Read(string path, long diskUsage, out bool fileSystemCannot)
        {
            Asked.Add($"{path}:{diskUsage}");
            fileSystemCannot = Cannot;
            return Cannot ? null : new UsageSplit(diskUsage - 192, 192);
        }
    }
}
