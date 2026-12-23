namespace Snip.Gdu.Report.Json;

/// <summary>Runs code on a thread whose stack is too small for one frame a level of a very deep tree.</summary>
internal static class SmallStack
{
    /// <summary>Runs the action to its end.</summary>
    public static void Run(ThreadStart action)
    {
        Thread thread = new(action, 256 * 1024);
        thread.Start();
        thread.Join();
    }
}
