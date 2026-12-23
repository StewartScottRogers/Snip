using System.Runtime.ExceptionServices;

namespace Snip.Miller.Dsl.Parser;

/// <summary>Runs code on a thread with a 256 KB stack, half of what the smallest stack snip meets has (macOS gives a secondary thread 512 KB).</summary>
internal static class SmallStackThread
{
    public static T Run<T>(Func<T> action)
    {
        T result = default!;
        ExceptionDispatchInfo? failure = null;
        Thread thread = new(
            () =>
            {
                try
                {
                    result = action();
                }
                catch (Exception exception)
                {
                    failure = ExceptionDispatchInfo.Capture(exception);
                }
            },
            256 * 1024);
        thread.Start();
        thread.Join();
        failure?.Throw();
        return result;
    }
}
