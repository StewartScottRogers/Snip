namespace Snip.Gdu;

/// <summary>
/// Gives this assembly's tests enough pool threads. Each test that runs the UI holds one until its scan is done, and the scan needs others:
/// on a busy machine the pool adds so few that scans had found nothing after 45 seconds.
/// </summary>
[TestClass]
public static class TestThreads
{
    private const int ForScans = 64;

    [AssemblyInitialize]
    public static void AddPoolThreads(TestContext context)
    {
        ThreadPool.GetMinThreads(out int workers, out int completionPorts);
        Assert.IsTrue(ThreadPool.SetMinThreads(workers + ForScans, completionPorts));
    }
}
