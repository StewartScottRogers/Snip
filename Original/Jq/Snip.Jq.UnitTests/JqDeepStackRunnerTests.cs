namespace Snip.Jq;

[TestClass]
public sealed class JqDeepStackRunnerTests
{
    [TestMethod]
    public void Run_Work_ReturnsItsResultFromAnotherThread()
    {
        int caller = Environment.CurrentManagedThreadId;
        int worker = caller;

        int result = JqDeepStackRunner.Run(() =>
        {
            worker = Environment.CurrentManagedThreadId;
            return 7;
        });

        Assert.AreEqual(7, result);
        Assert.AreNotEqual(caller, worker);
    }

    [TestMethod]
    public void Run_WorkThrows_RethrowsOnTheCaller()
    {
        InvalidOperationException thrown = Assert.ThrowsExactly<InvalidOperationException>(() => JqDeepStackRunner.Run(() => throw new InvalidOperationException("x")));

        Assert.AreEqual("x", thrown.Message);
    }
}
