namespace Snip.SideEffects;

[TestClass]
public sealed class SideEffectGateTests
{
    [TestMethod]
    public void EveryQuestion_OutsideAScope_IsAllowed()
    {
        SideEffectGate.ThrowIfFileWriteRefused("a.txt");
        SideEffectGate.ThrowIfProgramRefused("sort");
        SideEffectGate.ThrowIfTerminalRefused();

        Assert.IsFalse(SideEffectGate.IsRefusing);
        Assert.IsNull(SideEffectGate.FindFileWriteRefusal("a.txt"));
        Assert.IsNull(SideEffectGate.FindProgramRefusal("sort"));
    }

    [TestMethod]
    public void EveryQuestion_InsideAScope_IsRefusedWithItsReason()
    {
        using SideEffectRefusalScope scope = SideEffectGate.StartRefusing();

        Assert.IsTrue(SideEffectGate.IsRefusing);
        Assert.IsNull(scope.FirstRefusal);
        Assert.AreEqual("writing the file 'a.txt' is not allowed here", SideEffectGate.FindFileWriteRefusal("a.txt"));
        Assert.AreEqual("running 'sort' is not allowed here", SideEffectGate.FindProgramRefusal("sort"));
        Assert.ThrowsExactly<SideEffectRefusedException>(() => SideEffectGate.ThrowIfFileWriteRefused("a.txt"));
        Assert.ThrowsExactly<SideEffectRefusedException>(() => SideEffectGate.ThrowIfProgramRefused("sort"));
        Assert.AreEqual("opening the terminal is not allowed here", Assert.ThrowsExactly<SideEffectRefusedException>(SideEffectGate.ThrowIfTerminalRefused).Message);
        Assert.AreEqual("writing the file 'a.txt' is not allowed here", scope.FirstRefusal);
    }

    [TestMethod]
    public void Dispose_NestedScope_PutsBackTheOuterOneAndThenNone()
    {
        using (SideEffectRefusalScope outer = SideEffectGate.StartRefusing())
        {
            using (SideEffectGate.StartRefusing())
            {
                _ = SideEffectGate.FindProgramRefusal("inner");
            }

            _ = SideEffectGate.FindProgramRefusal("outer");
            Assert.AreEqual("running 'outer' is not allowed here", outer.FirstRefusal);
        }

        Assert.IsFalse(SideEffectGate.IsRefusing);
    }

    [TestMethod]
    public async Task StartRefusing_ThreadsAndTasksOfTheCaller_AreRefusedEvenAfterItEnds()
    {
        TaskCompletionSource ended = new();
        bool inThread = false;
        Task<bool> late;
        using (SideEffectGate.StartRefusing())
        {
            Thread thread = new(() => inThread = SideEffectGate.IsRefusing);
            thread.Start();
            thread.Join();
            late = Task.Run(async () =>
            {
                await ended.Task;
                return SideEffectGate.IsRefusing;
            });
        }

        ended.SetResult();

        Assert.IsTrue(inThread);
        Assert.IsTrue(await late);
        Assert.IsFalse(SideEffectGate.IsRefusing);
    }
}
