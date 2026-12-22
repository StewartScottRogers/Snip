using Snip.Walk;

namespace Snip.Fzf.Source.Walking;

[TestClass]
public sealed class FzfWalkerSystemTests
{
    [TestMethod]
    public void ForThisProcess_WalksTheDiskFromTheCurrentDirectory()
    {
        FzfWalkerSystem system = FzfWalkerSystem.ForThisProcess(_ => null);

        Assert.IsInstanceOfType<DiskWalkFileSystem>(system.FileSystem);
        Assert.AreEqual(Environment.CurrentDirectory, system.WorkingDirectory);
        Assert.AreEqual(OperatingSystem.IsWindows(), system.OnWindows);
        Assert.IsFalse(system.UsesForwardSlashes);
        Assert.IsNull(system.ReadLinkTarget(Path.GetTempPath()));
    }

    [TestMethod]
    [DataRow(true, true)]
    [DataRow(false, false)]
    public void ForThisProcess_MsystemSet_UsesForwardSlashesOnWindowsOnly(bool onWindows, bool expected)
    {
        FzfWalkerSystem system = FzfWalkerSystem.ForThisProcess(name => name == "MSYSTEM" ? string.Empty : null, onWindows);

        Assert.AreEqual(expected, system.UsesForwardSlashes);
    }

    [TestMethod]
    public void ForThisProcess_OffWindows_KnowsNoJunctions() =>
        Assert.IsFalse(FzfWalkerSystem.ForThisProcess(_ => null, onWindows: false).IsJunction("/a"));

    [TestMethod]
    public void ForThisProcess_NullReader_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfWalkerSystem.ForThisProcess(null!));
}
