namespace Snip.Gdu.Report.Devices;

[TestClass]
public sealed class SystemMountedDisksTests
{
    [TestMethod]
    public void For_EachPlatform_ChoosesItsReader()
    {
        Assert.IsInstanceOfType<LinuxMountedDiskReader>(SystemMountedDisks.For(linux: true, macOS: false));
        Assert.IsInstanceOfType<MacOsMountedDiskReader>(SystemMountedDisks.For(linux: false, macOS: true));
        Assert.IsInstanceOfType<UnsupportedMountedDiskReader>(SystemMountedDisks.For(linux: false, macOS: false));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void ForThisMachine_OnWindows_AnswersGdusError()
    {
        MountedDiskList list = SystemMountedDisks.ForThisMachine().Read(CancellationToken.None);

        Assert.AreEqual("Only Linux platform is supported for listing devices", list.Error);
        Assert.IsEmpty(list.Disks);
        Assert.IsEmpty(SystemMountedDisks.ForThisMachine().OtherMountPointsBelow(@"C:\", [], _ => null));
    }
}
