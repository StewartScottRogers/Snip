using Snip.SideEffects;

namespace Snip.Ripgrep.Searcher.Preprocessing;

[TestClass]
public sealed class SystemChildProcessStarterTests
{
    // The starter runs --pre, -z's decompressors and --hostname-bin.
    [TestMethod]
    public void Start_WhereProgramsAreRefused_StartsNothing()
    {
        using SideEffectRefusalScope scope = SideEffectGate.StartRefusing();

        Assert.ThrowsExactly<SideEffectRefusedException>(() => new SystemChildProcessStarter().Start(new ChildProcessCommand("gzip", ["-d", "-c"], "a.gz")));
        Assert.AreEqual("running 'gzip' is not allowed here", scope.FirstRefusal);
    }
}
