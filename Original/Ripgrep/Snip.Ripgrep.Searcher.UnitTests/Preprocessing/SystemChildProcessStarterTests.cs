using Snip.SideEffects;

namespace Snip.Ripgrep.Searcher.Preprocessing;

[TestClass]
public sealed class SystemChildProcessStarterTests
{
    // The starter runs --pre, -z's decompressors and --hostname-bin.
    [TestMethod]
    [DataRow("gzip")]
    [DataRow("pre.bat")]
    [DataRow("pre.cmd")]
    public void Start_WhereProgramsAreRefused_StartsNothing(string program)
    {
        using SideEffectRefusalScope scope = SideEffectGate.StartRefusing();

        Assert.ThrowsExactly<SideEffectRefusedException>(() => new SystemChildProcessStarter().Start(new ChildProcessCommand(program, ["d&ver&e.gz"], "d&ver&e.gz")));
        Assert.AreEqual($"running '{program}' is not allowed here", scope.FirstRefusal);
    }
}
