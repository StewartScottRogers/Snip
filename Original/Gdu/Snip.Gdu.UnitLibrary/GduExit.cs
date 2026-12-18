using Snip.Command.Abstractions;

namespace Snip.Gdu;

/// <summary>gdu's exit codes: 0 on success, 1 after printing <c>Error: </c> and the reason on standard error.</summary>
internal static class GduExit
{
    /// <summary>The run did what it was asked.</summary>
    public const int Success = 0;

    /// <summary>Every error gdu reports.</summary>
    public const int Error = 1;

    /// <summary>Prints <c>Error: <paramref name="message"/></c> on standard error.</summary>
    /// <param name="invocation">The run's streams.</param>
    /// <param name="message">gdu's message.</param>
    /// <returns><see cref="Error"/>.</returns>
    public static int Failure(SnipInvocation invocation, string message)
    {
        invocation.Error.Write($"Error: {message}\n");
        return Error;
    }
}
