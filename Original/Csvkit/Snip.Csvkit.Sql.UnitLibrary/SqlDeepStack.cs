using System.Runtime.ExceptionServices;

namespace Snip.Csvkit.Sql;

/// <summary>
/// Runs work on a thread whose stack holds the deepest recursion a parsed statement can cause
/// (<see cref="Parsing.Expressions.SqlNestingLimits"/>, ADR-0178). A stack overflow ends the process and cannot be caught,
/// so everything that parses SQL text or runs a statement starts here, whatever the size of its caller's stack.
/// </summary>
internal static class SqlDeepStack
{
    /// <summary>The stack's size in bytes, which is address space: memory is taken only as the recursion reaches it.</summary>
    internal const int Size = 128 * 1024 * 1024;

    [ThreadStatic]
    private static bool isDeep;

    /// <summary>Runs the work and returns its result, or throws what it threw; runs in place when already on such a stack.</summary>
    internal static T Run<T>(Func<T> work)
    {
        if (isDeep)
        {
            return work();
        }

        T result = default!;
        ExceptionDispatchInfo? thrown = null;
        Thread thread = new(
            () =>
            {
                isDeep = true;
                try
                {
                    result = work();
                }
                catch (Exception error)
                {
                    thrown = ExceptionDispatchInfo.Capture(error);
                }
            },
            Size);
        thread.Start();
        thread.Join();
        thrown?.Throw();
        return result;
    }
}
