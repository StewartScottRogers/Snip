using System.Runtime.InteropServices;
using System.Text;
using Snip.Gdu.Scanner.Unix;

namespace Snip.Gdu.Scanner.ExclusiveUsage;

/// <summary>The real system calls, on files in a temporary directory. Coverage is measured on Windows, where most do not run.</summary>
[TestClass]
public sealed class SystemSharedUsageMeterTests
{
    private string _directory = "";

    [TestInitialize]
    public void CreateDirectory() => _directory = Directory.CreateTempSubdirectory("snip-gdu-exclusive-").FullName;

    [TestCleanup]
    public void DeleteDirectory() => Directory.Delete(_directory, recursive: true);

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void ForThisMachine_OnWindows_MeasuresNothing() => Assert.IsNull(SystemSharedUsageMeter.ForThisMachine());

    /// <summary>The temporary directory may be on a file system without extent maps, which leaves its files unmeasured.</summary>
    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Measure_UnsharedFile_OwnsItsBytesOrIsUnmeasured()
    {
        string path = Path.Join(_directory, "file");
        using (FileStream file = File.Create(path))
        {
            file.Write(new byte[50_000]);
            file.Flush(flushToDisk: true);
        }

        long usage = LibcFileStatusReader.ForThisMachine()!.ReadWithoutFollowing(path)!.Value.DiskUsage;
        UsageSplit? split = SystemSharedUsageMeter.ForThisMachine()!.Measure(path, usage);

        if (split is not null)
        {
            Assert.IsInRange(1, usage, split.Value.Exclusive);
            Assert.AreEqual(0, split.Value.Shared);
        }
    }

    [TestMethod]
    [Timeout(10_000, CooperativeCancellation = false)]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Measure_PipeDeviceLinkOrMissingFile_IsUnmeasuredWithoutWaiting()
    {
        string pipe = Path.Join(_directory, "pipe");
        string link = Path.Join(_directory, "link");
        File.WriteAllBytes(Path.Join(_directory, "file"), new byte[5000]);
        File.CreateSymbolicLink(link, "file");
        Assert.AreEqual(0, MakePipe(Encoding.UTF8.GetBytes(pipe + "\0")), "mkfifo(3)");
        ISharedUsageMeter meter = SystemSharedUsageMeter.ForThisMachine()!;

        Assert.IsNull(meter.Measure(pipe, 8192));
        Assert.IsNull(meter.Measure("/dev/null", 8192));
        Assert.IsNull(meter.Measure(link, 8192));
        Assert.IsNull(meter.Measure(Path.Join(_directory, "missing"), 8192));
    }

    private static int MakePipe(byte[] path) => OperatingSystem.IsMacOS() ? MacMakePipe(path, 0x180) : LinuxMakePipe(path, 0x180);

    [DllImport("libc.so.6", EntryPoint = "mkfifo")]
    private static extern int LinuxMakePipe(byte[] path, uint mode);

    // mode_t is 16 bits on macOS.
    [DllImport("/usr/lib/libSystem.B.dylib", EntryPoint = "mkfifo")]
    private static extern int MacMakePipe(byte[] path, ushort mode);
}
