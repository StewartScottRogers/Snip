using System.Runtime.ExceptionServices;

namespace Snip.Jq;

/// <summary>
/// Runs <c>snip json</c>'s work on a thread of its own with a large stack. jq-1.8.2 keeps its own stack on the heap,
/// but Snip.Jq.Evaluator still nests one driver per level of non-tail recursion (<c>(. - 1 | f) + 1</c>, <c>[f]</c>)
/// on the thread's stack, about 1,000 levels on a default 1 MB stack; overflowing it kills the whole process (and
/// <c>snip-mcp</c> with it), which nothing can catch. A large stack is a safety margin, not the fix: that is moving
/// non-tail recursion onto the heap stack (BL-302). Only address space is reserved; pages are committed as used.
/// </summary>
internal static class JqDeepStackRunner
{
    /// <summary>The stack the work runs on: 256 MiB, about 256 times the default's recursion depth.</summary>
    public const int StackSize = 256 * 1024 * 1024;

    /// <summary>Runs <paramref name="work"/> on a new thread with a <see cref="StackSize"/> stack and waits for it.</summary>
    /// <param name="work">The work.</param>
    /// <returns>What the work returned.</returns>
    public static int Run(Func<int> work)
    {
        int result = 0;
        ExceptionDispatchInfo? failure = null;
        Thread thread = new(
            () =>
            {
                try
                {
                    result = work();
                }
                catch (Exception exception)
                {
                    failure = ExceptionDispatchInfo.Capture(exception);
                }
            },
            StackSize);
        thread.Start();
        thread.Join();
        failure?.Throw();
        return result;
    }
}
